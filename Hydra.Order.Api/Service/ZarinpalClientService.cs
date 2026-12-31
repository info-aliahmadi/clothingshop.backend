using Hydra.Kernel.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.DependencyInjection;
using Hydra.Kernel;
using Hydra.Kernel.Api;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models.Zarinpal;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;

namespace Hydra.Order.Core.Interfaces.Zarinpal
{
    public class ZarinpalClientService : IZarinpalClientService
    {
        private const string REQUEST_PATH = "pg/v4/payment/request.json";
        private const string VERIFY_PATH = "pg/v4/payment/verify.json";
        private const string START_PAY_PATH = "pg/StartPay/";

        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly IApiClient _apiClient;
        private readonly ZarinpalOptions _options;
        private readonly string _baseUrl;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="apiClient"></param>
        /// <param name="options"></param>
        /// <param name="localizer">Customer-facing payment messages.</param>
        // Use the same request snapshot as the checkout gateway.
        public ZarinpalClientService(
            [FromKeyedServices(nameof(ZarinpalClientService))] IApiClient apiClient,
            IOptionsSnapshot<ZarinpalOptions> options,
            IStringLocalizer<SharedResource> localizer)
        {
            _localizer = localizer;
            _apiClient = apiClient;
            _options = options.Value;
            // must be https://payment.zarinpal.com/ (or https://sandbox.zarinpal.com/ for sandbox)
            _baseUrl = _options.BaseUrl.TrimEnd('/') + "/";
            // PayPal-only installations may have no Zarinpal settings.
            if (_options.Configured) _apiClient.SetBaseAddress(_baseUrl);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="amount"></param>
        /// <param name="mobile"></param>
        /// <param name="email"></param>
        /// <param name="orderId"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<Result<ZarinpalCreatePaymentResponse>> CreatePaymentAsync(
             string orderId,
             int amount,
             string? mobile,
             string? email,
             CancellationToken cancellationToken = default)
        {
            // Fail before making a request when this deployment has no Zarinpal merchant.
            if (!_options.Configured)
                return new Result<ZarinpalCreatePaymentResponse>
                {
                    Status = ResultStatusEnum.Failed, Message = _localizer["ZarinpalNotConfigured"]
                };

            var request = new ZarinpalCreatePaymentRequest
            {
                merchant_id = _options.MerchantId,
                amount = amount,
                currency = "IRT", // This adapter accepts toman payments only.
                callback_url = _options.CallbackUrl,
                description = $"پرداخت سفارش به شماره: {orderId}",
                metadata = new ZarinpalCreatePaymentMetadataRequest
                {
                    mobile = NormalizeMobile(mobile),
                    email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
                    order_id = orderId
                }
            };

            try
            {
                var (_, response, _) = await _apiClient.PostWithErrorBodyAsync<
                    ZarinpalCreatePaymentRequest,
                    ZarinpalCreatePaymentResponse>(REQUEST_PATH, request, cancellationToken);

                if (response?.data is null || response.data.code != 100 || string.IsNullOrEmpty(response.data.authority))
                {
                    return new Result<ZarinpalCreatePaymentResponse>
                    {
                        Status = ResultStatusEnum.Failed,
                        Message = _localizer["ZarinpalCreationFailed"],
                        Errors = BuildErrors(response?.errors, _localizer["ZarinpalCreationFailed"]),
                        Data = response
                    };
                }

                response.RedirectUrl = _baseUrl + START_PAY_PATH + response.data.authority;

                return new Result<ZarinpalCreatePaymentResponse>
                {
                    Status = ResultStatusEnum.Succeeded,
                    Data = response
                };
            }
            catch (Exception)
            {
                return new Result<ZarinpalCreatePaymentResponse>
                {
                    Status = ResultStatusEnum.ExceptionThrowed,
                    Message = _localizer["ZarinpalCreationFailed"],
                };
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="amount"></param>
        /// <param name="authority"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<Result<ZarinpalVerifyPaymentResponse>> VerifyPaymentAsync(
                int amount,
                string authority,
                CancellationToken cancellationToken = default)
        {
            if (!_options.Configured)
                return new Result<ZarinpalVerifyPaymentResponse>
                {
                    Status = ResultStatusEnum.Failed, Message = _localizer["ZarinpalNotConfigured"]
                };

            var request = new ZarinpalVerifyPaymentRequest
            {
                merchant_id = _options.MerchantId,
                amount = amount,
                authority = authority
            };

            try
            {
                var (_, response, _) = await _apiClient.PostWithErrorBodyAsync<
                    ZarinpalVerifyPaymentRequest,
                    ZarinpalVerifyPaymentResponse>(VERIFY_PATH, request, cancellationToken);

                // 100 = verified, 101 = already verified (e.g. callback called twice)
                if (response?.data is null || (response.data.code != 100 && response.data.code != 101))
                {
                    return new Result<ZarinpalVerifyPaymentResponse>
                    {
                        Status = ResultStatusEnum.Failed,
                        Message = _localizer["ZarinpalVerificationFailed"],
                        Errors = BuildErrors(response?.errors, _localizer["ZarinpalVerificationFailed"]),
                        Data = response,
                    };
                }

                return new Result<ZarinpalVerifyPaymentResponse>
                {
                    Status = ResultStatusEnum.Succeeded,
                    Data = response
                };
            }
            catch (Exception)
            {
                return new Result<ZarinpalVerifyPaymentResponse>
                {
                    Status = ResultStatusEnum.ExceptionThrowed,
                    Message = _localizer["ZarinpalVerificationFailed"],
                };
            }
        }

        /// <summary>
        /// ZarinPal only accepts 09xxxxxxxxx. Converts +98/0098/98/9xxxxxxxxx forms; returns null if invalid
        /// (an invalid mobile causes a validation error, so it is better to omit it).
        /// </summary>
        private static string? NormalizeMobile(string? mobile)
        {
            if (string.IsNullOrWhiteSpace(mobile))
                return null;

            var digits = Regex.Replace(ToEnglishDigits(mobile), @"\D", "");

            if (digits.StartsWith("0098")) digits = "0" + digits[4..];
            else if (digits.StartsWith("98") && digits.Length == 12) digits = "0" + digits[2..];
            else if (digits.StartsWith("9") && digits.Length == 10) digits = "0" + digits;

            return Regex.IsMatch(digits, @"^09\d{9}$") ? digits : null;
        }

        private static string ToEnglishDigits(string value)
        {
            var chars = value.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                var c = chars[i];
                if (c >= '۰' && c <= '۹') chars[i] = (char)('0' + (c - '۰'));       // Persian
                else if (c >= '٠' && c <= '٩') chars[i] = (char)('0' + (c - '٠'));  // Arabic
            }
            return new string(chars);
        }

        // Keep the provider code for diagnostics without exposing the raw response to customers.
        private static List<Error> BuildErrors(ZarinpalErrorResponse? error, string message)
        {
            var errors = new List<Error>();
            if (error is not null)
                errors.Add(new Error(error.code.ToString(), message));
            return errors;
        }
    }
}
