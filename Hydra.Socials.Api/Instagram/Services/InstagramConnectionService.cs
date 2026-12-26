using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Socials.Core.Instagram.Configuration;
using Hydra.Socials.Core.Instagram.Domain;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramConnectionService : IInstagramConnectionService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IInstagramGraphClient _graphClient;
        private readonly InstagramTokenProtector _tokenProtector;
        private readonly InstagramOAuthStateService _stateService;
        private readonly InstagramOptions _options;
        private readonly IConfiguration _configuration;
        private readonly ILogger<InstagramConnectionService> _logger;

        public InstagramConnectionService(
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IInstagramGraphClient graphClient,
            InstagramTokenProtector tokenProtector,
            InstagramOAuthStateService stateService,
            IOptions<InstagramOptions> options,
            IConfiguration configuration,
            ILogger<InstagramConnectionService> logger)
        {
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _graphClient = graphClient;
            _tokenProtector = tokenProtector;
            _stateService = stateService;
            _options = options.Value;
            _configuration = configuration;
            _logger = logger;
        }

        public Result<InstagramConnectionModel> GetConfigurationStatus()
        {
            var result = new Result<InstagramConnectionModel>
            {
                Data = new InstagramConnectionModel
                {
                    IsConfigured = IsAppConfigured(),
                    AccountTypeHint = _options.AccountTypeHint,
                    IsActive = false
                }
            };
            return result;
        }

        public async Task<Result<InstagramConnectionModel>> GetConnectionAsync()
        {
            var result = new Result<InstagramConnectionModel>();
            var connection = await _queryRepository.Table<InstagramConnection>()
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.ConnectedAtUtc)
                .FirstOrDefaultAsync();

            if (connection == null)
            {
                result.Data = new InstagramConnectionModel
                {
                    IsConfigured = IsAppConfigured(),
                    AccountTypeHint = _options.AccountTypeHint,
                    IsActive = false
                };
                return result;
            }

            result.Data = Map(connection);
            result.Data.IsConfigured = IsAppConfigured();
            return result;
        }

        public Task<Result<InstagramOAuthStartModel>> GetAuthorizationUrlAsync(int adminUserId)
        {
            var result = new Result<InstagramOAuthStartModel>();
            if (!IsAppConfigured())
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = "Instagram app is not configured. Set Socials:Instagram AppId, AppSecret, and RedirectUri.";
                return Task.FromResult(result);
            }

            var state = _stateService.CreateState(adminUserId);
            var scope = string.Join(",", _options.Scopes.Where(s => !string.IsNullOrWhiteSpace(s)));
            var url =
                $"https://www.facebook.com/{_options.GraphApiVersion}/dialog/oauth" +
                $"?client_id={Uri.EscapeDataString(_options.AppId)}" +
                $"&redirect_uri={Uri.EscapeDataString(_options.RedirectUri)}" +
                $"&state={Uri.EscapeDataString(state)}" +
                $"&scope={Uri.EscapeDataString(scope)}" +
                "&response_type=code";
            Console.Write("________________________URL : " + url);
            result.Data = new InstagramOAuthStartModel { AuthorizationUrl = url };
            return Task.FromResult(result);
        }

        public string BuildFrontendRedirect(string query)
        {
            var frontendBase = (_configuration["CoreOrigin:Url"] ?? "http://localhost:3000").TrimEnd('/');
            var returnPath = string.IsNullOrWhiteSpace(_options.FrontendReturnPath)
                ? "/dashboard/instagram/connection"
                : _options.FrontendReturnPath;
            var q = string.IsNullOrWhiteSpace(query) ? string.Empty : (query.StartsWith('?') ? query : "?" + query);
            return $"{frontendBase}{returnPath}{q}";
        }

        public async Task<Result<string>> HandleOAuthCallbackAsync(string code, string state)
        {
            var result = new Result<string>();

            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Data = BuildFrontendRedirect("error=missing_code");
                return result;
            }

            if (!_stateService.TryValidate(state, out var adminUserId))
            {
                result.Status = ResultStatusEnum.IsNotAuthorized;
                result.Data = BuildFrontendRedirect("error=invalid_state");
                return result;
            }

            try
            {
                var shortLived = await _graphClient.ExchangeCodeForTokenAsync(code);
                if (string.IsNullOrWhiteSpace(shortLived?.AccessToken))
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Data = BuildFrontendRedirect("error=token_exchange_failed");
                    return result;
                }

                var longLived = await _graphClient.ExchangeForLongLivedTokenAsync(shortLived.AccessToken)
                               ?? shortLived;

                var pageAccount = await _graphClient.ResolveInstagramBusinessAccountAsync(longLived.AccessToken!);
                if (pageAccount == null || string.IsNullOrWhiteSpace(pageAccount.InstagramUserId))
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Message = "No Instagram Business account linked to a Facebook Page was found.";
                    result.Data = BuildFrontendRedirect("error=no_business_account");
                    return result;
                }

                if (_options.RequireFacebookPage && string.IsNullOrWhiteSpace(pageAccount.PageId))
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Data = BuildFrontendRedirect("error=page_required");
                    return result;
                }

                var tokenForProfile = pageAccount.PageAccessToken ?? longLived.AccessToken!;
                var profile = await _graphClient.GetInstagramProfileAsync(pageAccount.InstagramUserId, tokenForProfile);

                var existing = await _queryRepository.Table<InstagramConnection>()
                    .FirstOrDefaultAsync(x => x.InstagramUserId == pageAccount.InstagramUserId);

                var now = DateTime.UtcNow;
                DateTime? expires = longLived.ExpiresIn.HasValue
                    ? now.AddSeconds(longLived.ExpiresIn.Value)
                    : now.AddDays(60);

                if (existing == null)
                {
                    existing = new InstagramConnection
                    {
                        InstagramUserId = pageAccount.InstagramUserId,
                        ConnectedAtUtc = now
                    };
                    await _commandRepository.InsertAsync(existing);
                }

                existing.Username = profile?.Username;
                existing.Name = profile?.Name;
                existing.ProfilePictureUrl = profile?.ProfilePictureUrl;
                existing.FacebookPageId = pageAccount.PageId;
                existing.FacebookPageName = pageAccount.PageName;
                existing.EncryptedAccessToken = _tokenProtector.Protect(longLived.AccessToken!);
                existing.EncryptedPageAccessToken = string.IsNullOrWhiteSpace(pageAccount.PageAccessToken)
                    ? null
                    : _tokenProtector.Protect(pageAccount.PageAccessToken);
                existing.TokenExpiresAtUtc = expires;
                existing.GrantedScopes = string.Join(",", _options.Scopes);
                existing.ConnectedByUserId = adminUserId;
                existing.UpdatedAtUtc = now;
                existing.IsActive = true;

                // Deactivate other connections (single active account for now)
                var others = await _queryRepository.Table<InstagramConnection>()
                    .Where(x => x.Id != existing.Id && x.IsActive)
                    .ToListAsync();
                foreach (var other in others)
                {
                    other.IsActive = false;
                    other.UpdatedAtUtc = now;
                }

                await _commandRepository.SaveChangesAsync();

                result.Data = BuildFrontendRedirect("connected=1");
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Instagram OAuth callback failed");
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Data = BuildFrontendRedirect("error=exception");
                return result;
            }
        }

        public async Task<Result> DisconnectAsync(int adminUserId)
        {
            var result = new Result();
            var connections = await _queryRepository.Table<InstagramConnection>()
                .Where(x => x.IsActive)
                .ToListAsync();

            if (connections.Count == 0)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "No active Instagram connection.";
                return result;
            }

            var now = DateTime.UtcNow;
            foreach (var connection in connections)
            {
                connection.IsActive = false;
                connection.UpdatedAtUtc = now;
                connection.EncryptedAccessToken = _tokenProtector.Protect("revoked:" + Guid.NewGuid());
                connection.EncryptedPageAccessToken = null;
            }

            await _commandRepository.SaveChangesAsync();
            _logger.LogInformation("Instagram disconnected by admin {UserId}", adminUserId);
            return result;
        }

        private bool IsAppConfigured() =>
            !string.IsNullOrWhiteSpace(_options.AppId)
            && !string.IsNullOrWhiteSpace(_options.AppSecret)
            && !string.IsNullOrWhiteSpace(_options.RedirectUri);

        private InstagramConnectionModel Map(InstagramConnection connection) => new()
        {
            Id = connection.Id,
            InstagramUserId = connection.InstagramUserId,
            Username = connection.Username,
            Name = connection.Name,
            ProfilePictureUrl = connection.ProfilePictureUrl,
            FacebookPageId = connection.FacebookPageId,
            FacebookPageName = connection.FacebookPageName,
            TokenExpiresAtUtc = connection.TokenExpiresAtUtc,
            GrantedScopes = connection.GrantedScopes,
            ConnectedByUserId = connection.ConnectedByUserId,
            ConnectedAtUtc = connection.ConnectedAtUtc,
            IsActive = connection.IsActive,
            AccountTypeHint = _options.AccountTypeHint
        };
    }
}
