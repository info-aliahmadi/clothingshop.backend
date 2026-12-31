using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using Hydra.Kernel.Api;
using Microsoft.Extensions.DependencyInjection;
using Hydra.Order.Core.Interfaces.Paypal;
using Hydra.Order.Core.Models.Paypal;
using Microsoft.Extensions.Options;

namespace Hydra.Order.Api.Services;

public sealed class PaypalClientService : IPaypalClientService
{
    private const string TOKEN_PATH = "v1/oauth2/token";
    private const string ORDERS_PATH = "v2/checkout/orders";
    private readonly IApiClient _apiClient;
    private readonly PayPalOptions _options;
    // Reuse the access token only within the current checkout scope.
    private string? _token;

    public PaypalClientService(
        [FromKeyedServices(nameof(PaypalClientService))] IApiClient apiClient,
        IOptionsSnapshot<PayPalOptions> options)
    {
        _apiClient = apiClient;
        _options = options.Value;
        // Disabled installations can resolve the service without PayPal credentials.
        if (_options.Configured) _apiClient.SetBaseAddress(_options.BaseUrl);
    }

    private async Task<string> AuthenticateAsync()
    {
        if (!_options.Configured) throw new InvalidOperationException("PayPal is not configured.");
        using var request = new HttpRequestMessage(HttpMethod.Post, TOKEN_PATH);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.ClientId}:{_options.ClientSecret}")));
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });
        using var response = await _apiClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponseModel>();
        return !string.IsNullOrWhiteSpace(auth?.access_token) ? auth.access_token :
            throw new InvalidDataException("PayPal authentication failed.");
    }

    private async Task<T> SendAsync<T>(string path, string? requestId = null, object? payload = null) where T : class
    {
        using var request = new HttpRequestMessage(requestId == null ? HttpMethod.Get : HttpMethod.Post,
            ORDERS_PATH + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token ??= await AuthenticateAsync());
        if (requestId != null)
        {
            request.Headers.Add("PayPal-Request-Id", requestId);
            // Request the full order so the capture amount and receipt can be checked locally.
            request.Headers.Add("Prefer", "return=representation");
            request.Content = JsonContent.Create(payload ?? new { });
        }
        using var response = await _apiClient.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity && path.EndsWith("/capture", StringComparison.Ordinal))
        {
            using var error = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
            if (error.RootElement.TryGetProperty("details", out var details) &&
                details.EnumerateArray().Any(item => item.TryGetProperty("issue", out var issue)
                    && issue.GetString() == "INSTRUMENT_DECLINED"))
                throw new PayPalDeclinedException();
        }
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidDataException("Missing PayPal response.");
    }

    public async Task<PayPalOrder> CreateOrderAsync(decimal amount, string currency, string reference)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount || currency is not ("USD" or "EUR"))
            throw new ArgumentException("Invalid PayPal amount or currency.");
        // The browser uses this hint for navigation only. Verification checks the stored purpose and owner.
        var callback = reference switch
        {
            _ when reference.StartsWith("credit-topup-", StringComparison.Ordinal) => _options.CallbackUrl + "?purpose=creditTopUp",
            _ when reference.StartsWith("gift-card-", StringComparison.Ordinal) => _options.CallbackUrl + "?purpose=giftCard",
            _ => _options.CallbackUrl
        };
        // Each new approval attempt gets a distinct request ID and the local order reference.
        var response = await SendAsync<CreateOrderResponseModel>("", Guid.NewGuid().ToString(), new
        {
            intent = "CAPTURE",
            purchase_units = new[] { new
            {
                reference_id = reference,
                amount = new { currency_code = currency, value = amount.ToString("F2", CultureInfo.InvariantCulture) }
            } },
            payment_source = new { paypal = new { experience_context = new
            {
                user_action = "PAY_NOW", shipping_preference = "NO_SHIPPING",
                return_url = callback, cancel_url = callback + (callback.Contains('?') ? "&" : "?") + "cancelled=1"
            } } }
        });
        // Only redirect customers to the approval host for this environment.
        var approval = response.links?.FirstOrDefault(link => link.rel is "payer-action" or "approve");
        var host = _options.Mode == "Live" ? "www.paypal.com" : "www.sandbox.paypal.com";
        if (!ValidId(response.id) || !Uri.TryCreate(approval?.href, UriKind.Absolute, out var url) ||
            url.Scheme != "https" || !url.IsDefaultPort || url.Host != host || url.UserInfo.Length != 0)
            throw new InvalidDataException("Invalid PayPal approval link.");
        return new(response.id, url.AbsoluteUri);
    }

    private static bool ValidId(string? value) => Regex.IsMatch(value ?? "", @"\A[A-Z0-9]{1,30}\z");
    private static string PathFor(PayPalPayment expected) => ValidId(expected.Id) ? "/" + expected.Id :
        throw new InvalidDataException("Invalid PayPal order ID.");

    public async Task<string?> GetCompletedCaptureAsync(PayPalPayment expected)
    {
        var response = await SendAsync<CaptureOrderResponseModel>(PathFor(expected));
        var unit = MatchUnit(response, expected);
        if (response.status == "APPROVED" && unit.payments?.captures is not { Count: > 0 }) return null;
        return Receipt(response, expected, unit);
    }

    public async Task<string> CaptureOrderAsync(PayPalPayment expected)
    {
        // The same remote order always gets the same capture request ID, including after a timeout.
        var response = await SendAsync<CaptureOrderResponseModel>(PathFor(expected) + "/capture", "capture-" + expected.Id);
        return Receipt(response, expected, MatchUnit(response, expected));
    }

    private static bool Matches(AmountModel? value, PayPalPayment expected) =>
        value?.currency_code == expected.Currency &&
        decimal.TryParse(value.value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) &&
        amount == expected.Amount;

    // Hydra sends one purchase unit per order. Reject partial or unrelated settlements.
    private static PurchaseUnitModel MatchUnit(CaptureOrderResponseModel order, PayPalPayment expected)
    {
        if (order.id != expected.Id || order.purchase_units is not [var unit] ||
            unit.reference_id != expected.Reference || !Matches(unit.amount, expected))
            throw new InvalidDataException("PayPal order does not match the payment.");
        return unit;
    }

    // A completed PayPal order alone does not guarantee that the capture succeeded.
    private static string Receipt(CaptureOrderResponseModel response, PayPalPayment expected, PurchaseUnitModel unit)
    {
        if (unit.payments?.captures is [{ status: "DECLINED" or "FAILED" }])
            throw new PayPalDeclinedException();
        if (response.status != "COMPLETED" || unit.payments?.captures is not [var capture] ||
            capture.status != "COMPLETED" || !capture.final_capture || !ValidId(capture.id) ||
            !Matches(capture.amount, expected))
            throw new InvalidDataException("PayPal capture is incomplete or does not match the payment.");
        return capture.id;
    }
}
