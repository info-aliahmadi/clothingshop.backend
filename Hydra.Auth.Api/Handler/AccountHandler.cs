using Google.Apis.Auth;
using Hydra.Auth.Domain;
using Hydra.Auth.Interface;
using Hydra.Auth.Models;
using Hydra.Infrastructure.Notification.Email.Interface;
using Hydra.Infrastructure.Notification.Email.Models;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Infrastructure.Notification.Sms.Interface;
using Hydra.Infrastructure.Notification.Sms.Models;
using Hydra.Kernel;
using Hydra.Kernel.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using MiniValidation;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Hydra.Auth.Api.Handler
{
    public class AccountHandler
    {
        public static async Task<IResult> Test()
        {
            return Results.Ok(true);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_repository"></param>
        /// <param name="_userManager"></param>
        /// <param name="_roleManager"></param>
        /// <param name="_signInManager"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <returns></returns>
        public static async Task<IResult> InitializeHandler(
            IQueryRepository _repository,
            UserManager<User> _userManager,
            RoleManager<Role> _roleManager,
            SignInManager<User> _signInManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
            ILogger<AccountHandler> _logger
            )
        {
            var result = new AccountResult();

            var user = new User
            {
                RegisterDate = DateTime.UtcNow,
                Name = "admin",
                UserName = "admin@admin.com",
                Email = "admin@admin.com",
                EmailConfirmed = true,
                DefaultTheme = DefaultSetting.DEFAULT_THEME,
                DefaultLanguage = DefaultSetting.DEFAULT_LANGUAGE
            };


            if (!await _roleManager.RoleExistsAsync("SuperAdmin"))
                await _roleManager.CreateAsync(new Role() { Name = "SuperAdmin", NormalizedName = "SUPERADMIN" });


            var isExist = _repository.Table<User>().Any(x => x.UserName == "admin");
            if (!isExist)
            {
                var identityResult = await _userManager.CreateAsync(user, "admin");
                await _userManager.AddToRoleAsync(user, "SuperAdmin");

                if (identityResult.Succeeded)
                {
                    return Results.Ok(result);
                }
                else
                {
                    foreach (var error in identityResult.Errors)
                    {
                        _logger.LogError(_sharedlocalizer["{0}; Requested By: {1}"], error.Description,
                            "admin@admin.com");
                        result.Errors = new List<string>()
                            {
                                error.Description
                            };
                    }

                    _logger.LogError(_sharedlocalizer["The user could not create a new account.; Requested By: {0}"],
                        "admin@admin.com");
                    result.Status = AccountStatusEnum.Failed;

                    return Results.Ok(result);

                }
            }

            //var setting = new setting

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_repository"></param>
        /// <param name="_emailSender"></param>
        /// <param name="_userManager"></param>
        /// <param name="_roleManager"></param>
        /// <param name="_signInManager"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <param name="registerModel"></param>
        /// <returns></returns>
        public static async Task<IResult> RegisterHandler(
             IQueryRepository _repository,
             IEmailService _emailSender,
             IAdminNotificationService _adminNotificationService,
             ICustomerNotificationService _customerNotificationService,
             UserManager<User> _userManager,
             RoleManager<Role> _roleManager,
             SignInManager<User> _signInManager,
             IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger,
             [FromBody] RegisterModel registerModel
             )
        {
            var result = new AccountResult();

            // Auto-set UserName from Email
            registerModel.UserName = registerModel.Email;

            var user = new User
            { RegisterDate = DateTime.UtcNow, Name = registerModel.Name, UserName = registerModel.UserName, Email = registerModel.Email, PhoneNumber = registerModel.PhoneNumber };


            if (!await _roleManager.RoleExistsAsync("user"))
                await _roleManager.CreateAsync(new Role() { Name = "user" });


            var isExist = _repository.Table<User>().Any(x => x.Email == registerModel.Email || (registerModel.PhoneNumber != null && x.PhoneNumber == registerModel.PhoneNumber));
            if (!isExist)
            {
                var identityResult = await _userManager.CreateAsync(user, registerModel.Password);


                if (identityResult.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, "User");

                    var notifySubject = _sharedlocalizer["AdminEmailNewCustomerSubject"].Value;
                    await _adminNotificationService.NotifyAsync(AdminNotificationEvent.NewCustomer, notifySubject, [
                        (_sharedlocalizer["AdminLabelName"].Value, user.Name ?? "-"),
                        (_sharedlocalizer["AdminLabelEmail"].Value, user.Email ?? "-"),
                        (_sharedlocalizer["AdminLabelPhone"].Value, user.PhoneNumber ?? "-"),
                        (_sharedlocalizer["AdminLabelUserId"].Value, user.Id.ToString()),
                    ]);
                    await _customerNotificationService.NotifyAsync(CustomerNotificationEvent.Welcome, new CustomerNotificationPayload
                    {
                        ToEmail = user.Email,
                        ToPhone = user.PhoneNumber,
                        CustomerName = user.Name,
                        UserId = user.Id,
                    });

                    if (_userManager.Options.SignIn.RequireConfirmedEmail)
                    {
                        result.Status = AccountStatusEnum.RequireConfirmedEmail;
                        var emailRequest = new EmailMessage();
                        //For more information on how to enable account confirmation and password reset please visit http://go.microsoft.com/fwlink/?LinkID=532713
                        //Send an email with this link
                        var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                        var callbackUrl = string.Format("ConfirmEmail/Account/{0}/{1}/{2}", user.Id, code, "");

                        emailRequest.Subject = _sharedlocalizer["ConfirmEmail"];
                        emailRequest.Content =
                            string.Format(
                                _sharedlocalizer[
                                    "Please confirm your account by clicking this link: <a href='{0}'>link</a>"],
                                callbackUrl);
                        emailRequest.ToAddresses.Add(new EmailAddress() { Address = registerModel.Email });
                        try
                        {
                            _emailSender.Send(emailRequest);

                            result.Status = AccountStatusEnum.Succeeded;
                            return Results.Ok(result);
                        }
                        catch (Exception e)
                        {
                            _logger.LogError(e.Message);
                            result.Errors.Add(string.Format(_sharedlocalizer["{0} action throws an error"]));
                            return Results.Ok(result);
                        }
                    }

                    result.Status = AccountStatusEnum.Succeeded;
                    return Results.Ok(result);
                }
                if (identityResult.Errors.Any())
                {
                    foreach (var error in identityResult.Errors)
                    {
                        _logger.LogError(_sharedlocalizer["{0}; Requested By: {1}"], error.Description,
                            registerModel.Email);
                        result.Errors.Add(error.Description);
                    }

                    _logger.LogError(_sharedlocalizer["The user could not create a new account.; Requested By: {0}"],
                        registerModel.Email);
                    result.Status = AccountStatusEnum.Failed;

                    return Results.Ok(result);
                }
                else
                {
                    return Results.Ok(result);
                }
            }
            else
            {
                _logger.LogError(_sharedlocalizer["UsernameOrEmailAlreadyExists"],
                    registerModel.Email);
                result.Status = AccountStatusEnum.Failed;

                return Results.Ok(result);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_userManager"></param>
        /// <param name="userPrincipal"></param>
        /// <returns></returns>
        public static async Task<IResult> DeleteCurrentHandler(
            UserManager<User> _userManager,
            IUserService _userService,
            ClaimsPrincipal userPrincipal)
        {
            var result = new Result();
            var userIdentity = userPrincipal.GetUserId();

            if (userIdentity == null)
            {
                result.Status = ResultStatusEnum.IsNotAuthorized;
                return Results.Ok(result);

            }
            var deletedResult = await _userService.DeleteUser(userIdentity);

            return Results.Ok(deletedResult);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="tokenService"></param>
        /// <param name="_userManager"></param>
        /// <param name="_signInManager"></param>
        /// <param name="rememberMe"></param>
        /// <returns></returns>
        public static async Task<IResult> LoginHandler(
            ITokenService tokenService,
            UserManager<User> _userManager,
            SignInManager<User> _signInManager,
            LoginModel loginModel)
        {
            var result = new Result<UserModel>();
            // This doesn't count login failures towards account lockout
            // To enable password failures to trigger account lockout, set lockoutOnFailure: true

            var user = loginModel.Username.Contains('@')
                ? await _userManager.FindByEmailAsync(loginModel.Username)
                : await _userManager.FindByNameAsync(loginModel.Username);

            if (user == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                return Results.Ok(result);
            }
            var signInResult = await _signInManager.CheckPasswordSignInAsync(user, loginModel.Password, true);
            if (signInResult.Succeeded)
            {
                if (signInResult.RequiresTwoFactor)
                {
                    result.Status = ResultStatusEnum.RequiresTwoFactor;
                    return Results.Ok(result);
                }

                if (signInResult.IsLockedOut)
                {
                    result.Status = ResultStatusEnum.IsLockedOut;
                    return Results.Ok(result);
                }
                DateTime expireDate = loginModel.RememberMe ? DateTime.UtcNow.AddMonths(6) : DateTime.UtcNow.AddHours(3);
                var token = tokenService.CreateToken(user, expireDate);

                var roles = await _userManager.GetRolesAsync(user);
                var userModel = new UserModel()
                {
                    Id = user.Id,
                    Name = user.Name,
                    UserName = user.UserName,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber,
                    Avatar = user.Avatar,
                    DefaultLanguage = user.DefaultLanguage,
                    DefaultTheme = user.DefaultTheme,
                    Roles = roles,
                    AccessToken = token,
                    AccessTokenExpires = expireDate,
                };
                result.Data = userModel;
                return Results.Ok(result);
            }
            else
            {
                result.Message = signInResult.ToString();

                result.Status = ResultStatusEnum.IsNotAuthorized;

                if (signInResult.IsLockedOut)
                    result.Status = ResultStatusEnum.IsLockedOut;

                if (signInResult.IsNotAllowed)
                    result.Status = ResultStatusEnum.IsNotAllowed;

                return Results.Ok(result);
            }
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="tokenService"></param>
        /// <param name="_userManager"></param>
        /// <param name="_signInManager"></param>
        /// <param name="rememberMe"></param>
        /// <returns></returns>
        public static async Task<IResult> LoginWithJwtHandler(
            ITokenService tokenService,
            UserManager<User> _userManager,
            SignInManager<User> _signInManager,
            string userName,
            string password,
            bool rememberMe)
        {
            var result = new AccountResult();
            // This doesn't count login failures towards account lockout
            // To enable password failures to trigger account lockout, set lockoutOnFailure: true

            var user = await _userManager.FindByNameAsync(userName);

            var signInResult = await _signInManager.CheckPasswordSignInAsync(user, password, true);
            if (signInResult.Succeeded)
            {
                DateTime? expireDate = rememberMe ? DateTime.UtcNow.AddMonths(6) : null;
                var token = tokenService.CreateToken(user, expireDate);
                result.Status = AccountStatusEnum.Succeeded;


                if (signInResult.RequiresTwoFactor)
                {
                    result.Status = AccountStatusEnum.RequiresTwoFactor;
                    return Results.Ok(result);
                }

                if (signInResult.IsLockedOut)
                {
                    result.Status = AccountStatusEnum.IsLockedOut;
                    return Results.Ok(result);
                }

                return Results.Ok(token);
            }
            else
            {
                return Results.Ok(result);
            }
        }


        public static IResult SendOtpCodeHandler(
            UserManager<User> _userManager,
            ISmsService _smsSender,
            IStringLocalizer<SharedResource> _sharedlocalizer,
            ILogger<AccountHandler> _logger,
            IMemoryCache _cache,
            [FromBody] AddPhoneNumberModel model)
        {
            var result = new AccountResult();

            // Rate limit: 1 request per 60 seconds per phone
            var throttleKey = $"otp:throttle:{model.PhoneNumber}";
            if (_cache.TryGetValue(throttleKey, out _))
            {
                result.Status = AccountStatusEnum.Failed;
                result.Errors.Add(_sharedlocalizer["PleaseWaitBeforeNewCode"]);
                return Results.Ok(result);
            }

            if (!_smsSender.IsEnabled())
            {
                result.Status = AccountStatusEnum.Failed;
                result.Errors.Add(_sharedlocalizer["SmsServiceNotEnabled"]);
                return Results.Ok(result);
            }

            // Generate 6-digit code
            var random = new Random();
            var code = random.Next(10000, 99999).ToString();

            // Store OTP in cache: 5 minute TTL, max 3 attempts
            var otpKey = $"otp:phone:{model.PhoneNumber}";
            var otpEntry = new OtpEntry { Code = code, CreatedAt = DateTime.UtcNow, AttemptCount = 0 };
            _cache.Set(otpKey, otpEntry, TimeSpan.FromMinutes(5));

            // Set throttle: 60 seconds
            _cache.Set(throttleKey, true, TimeSpan.FromSeconds(60));

            // Send SMS
            // Enable Sms Provider
            try
            {
                var sms = new SmsMessage
                {
                    Text = _sharedlocalizer["VerificationCodeSms", code]
                };
                sms.ToNumbers.Add(model.PhoneNumber);
                //_smsSender.Send(sms);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Failed to send SMS to {PhoneNumber}", model.PhoneNumber);
                result.Status = AccountStatusEnum.Failed;
                result.Errors.Add(_sharedlocalizer["FailedToSendVerificationCode"]);
                return Results.Ok(result);
            }

            result.Status = AccountStatusEnum.OtpSent;
            return Results.Ok(result);
        }


        public static async Task<IResult> VerifyOtpAndLoginHandler(
            ITokenService tokenService,
            UserManager<User> _userManager,
            SignInManager<User> _signInManager,
            RoleManager<Role> _roleManager,
            IQueryRepository _repository,
            IStringLocalizer<SharedResource> _sharedlocalizer,
            ILogger<AccountHandler> _logger,
            IMemoryCache _cache,
            [FromBody] VerifyPhoneNumberModel model)
        {
            var result = new Result<UserModel>();

            // Retrieve OTP from cache
            var otpKey = $"otp:phone:{model.PhoneNumber}";
            // Rate limit: 1 request per 60 seconds per phone
            var throttleKey = $"otp:throttle:{model.PhoneNumber}";

            if (!_cache.TryGetValue<OtpEntry>(otpKey, out var otpEntry))
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Errors.Add(new Error("Code", _sharedlocalizer["VerificationCodeExpiredOrNotSent"]));
                return Results.Ok(result);
            }

            // Validate attempts
            if (otpEntry.AttemptCount >= 3)
            {
                _cache.Remove(otpKey);
                result.Status = ResultStatusEnum.Failed;
                result.Errors.Add(new Error("Code", _sharedlocalizer["TooManyVerificationAttempts"]));
                return Results.Ok(result);
            }

            // Validate code
            if (otpEntry.Code != model.Code)
            {
                otpEntry.AttemptCount++;
                _cache.Set(otpKey, otpEntry, TimeSpan.FromMinutes(5));
                result.Status = ResultStatusEnum.NotFound;
                result.Errors.Add(new Error("Code", _sharedlocalizer["InvalidVerificationCode"]));
                return Results.Ok(result);
            }

            // Code valid — remove from cache
            _cache.Remove(otpKey);
            _cache.Remove(throttleKey);

            // Find user by phone number
            var user = _userManager.Users.FirstOrDefault(u => u.PhoneNumber == model.PhoneNumber);

            // Auto-register if not found
            if (user == null)
            {
                var shortId = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
                    .Replace("+", "").Replace("/", "").Replace("!", "").Replace("=", "")[..10];
                var phoneUsername = $"user_{shortId}";
                user = new User
                {
                    UserName = phoneUsername,
                    PhoneNumber = model.PhoneNumber,
                    PhoneNumberConfirmed = true,
                    RegisterDate = DateTime.UtcNow,
                    Name = phoneUsername
                };

                if (!await _roleManager.RoleExistsAsync("user"))
                    await _roleManager.CreateAsync(new Role() { Name = "user" });

                var identityResult = await _userManager.CreateAsync(user);
                if (!identityResult.Succeeded)
                {
                    _logger.LogError("Failed to auto-register user for phone {PhoneNumber}", model.PhoneNumber);
                    result.Status = ResultStatusEnum.Failed;
                    foreach (var error in identityResult.Errors)
                    {
                        result.Errors.Add(new Error("User", error.Description));
                    }
                    return Results.Ok(result);
                }

                await _userManager.AddToRoleAsync(user, "User");
            }

            // Generate JWT
            DateTime expireDate = model.RememberMe ? DateTime.UtcNow.AddMonths(6) : DateTime.UtcNow.AddHours(3);
            var token = tokenService.CreateToken(user, expireDate);

            var roles = await _userManager.GetRolesAsync(user);
            var userModel = new UserModel()
            {
                Id = user.Id,
                Name = user.Name,
                UserName = user.UserName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Avatar = user.Avatar,
                DefaultLanguage = user.DefaultLanguage,
                DefaultTheme = user.DefaultTheme,
                Roles = roles,
                AccessToken = token,
                AccessTokenExpires = expireDate,
            };
            result.Data = userModel;
            return Results.Ok(result);
        }

        /// <summary>
        /// Exchanges a verified Google ID token for the same UserModel + JWT shape as password/OTP login.
        /// Creates a storefront user when needed, or links Google to an existing account with the same verified email.
        /// </summary>
        public static async Task<IResult> GoogleLoginHandler(
            ITokenService tokenService,
            UserManager<User> _userManager,
            RoleManager<Role> _roleManager,
            IConfiguration configuration,
            IAdminNotificationService _adminNotificationService,
            ICustomerNotificationService _customerNotificationService,
            IStringLocalizer<SharedResource> _sharedlocalizer,
            ILogger<AccountHandler> _logger,
            [FromBody] GoogleLoginModel model)
        {
            var result = new Result<UserModel>();

            if (string.IsNullOrWhiteSpace(model.IdToken))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Errors.Add(new Error("IdToken", _sharedlocalizer["InvalidToken"] ?? "Invalid Google token."));
                return Results.Ok(result);
            }

            var googleClientId = configuration["Authentication:Google:ClientId"];
            if (string.IsNullOrWhiteSpace(googleClientId))
            {
                _logger.LogError("Authentication:Google:ClientId is not configured.");
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = "Google sign-in is not configured.";
                return Results.Ok(result);
            }

            // Prefer Cloudflare (or other) JWKS proxy when configured — Iran IPs get 403
            // from www.googleapis.com/oauth2/v3/certs.
            var jwksUrl = configuration["Authentication:Google:JwksUrl"];
            GoogleIdTokenProfile? payload;
            try
            {
                payload = !string.IsNullOrWhiteSpace(jwksUrl)
                    ? await ValidateGoogleIdTokenFromJwksAsync(model.IdToken, googleClientId, jwksUrl, _logger)
                    : await ValidateGoogleIdTokenDirectAsync(model.IdToken, googleClientId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Google ID token validation failed.");
                result.Status = ResultStatusEnum.IsNotAuthorized;
                result.Errors.Add(new Error("IdToken", _sharedlocalizer["InvalidToken"] ?? "Invalid Google token."));
                return Results.Ok(result);
            }

            if (payload == null || string.IsNullOrWhiteSpace(payload.Email) || !payload.EmailVerified)
            {
                result.Status = ResultStatusEnum.IsNotAllowed;
                result.Errors.Add(new Error("Email", "A verified Google email is required."));
                return Results.Ok(result);
            }

            const string loginProvider = "Google";
            var providerKey = payload.Subject;

            var user = await _userManager.FindByLoginAsync(loginProvider, providerKey);
            var isNewUser = false;

            if (user == null)
            {
                user = await _userManager.FindByEmailAsync(payload.Email);
                if (user != null)
                {
                    var linkResult = await _userManager.AddLoginAsync(
                        user,
                        new UserLoginInfo(loginProvider, providerKey, loginProvider));
                    if (!linkResult.Succeeded)
                    {
                        result.Status = ResultStatusEnum.Failed;
                        foreach (var error in linkResult.Errors)
                            result.Errors.Add(new Error("User", error.Description));
                        return Results.Ok(result);
                    }
                }
                else
                {
                    user = new User
                    {
                        UserName = payload.Email,
                        Email = payload.Email,
                        EmailConfirmed = true,
                        Name = string.IsNullOrWhiteSpace(payload.Name) ? payload.Email : payload.Name,
                        RegisterDate = DateTime.UtcNow,
                    };

                    if (!await _roleManager.RoleExistsAsync("user"))
                        await _roleManager.CreateAsync(new Role() { Name = "user" });

                    var createResult = await _userManager.CreateAsync(user);
                    if (!createResult.Succeeded)
                    {
                        result.Status = ResultStatusEnum.Failed;
                        foreach (var error in createResult.Errors)
                            result.Errors.Add(new Error("User", error.Description));
                        return Results.Ok(result);
                    }

                    await _userManager.AddToRoleAsync(user, "User");

                    var linkResult = await _userManager.AddLoginAsync(
                        user,
                        new UserLoginInfo(loginProvider, providerKey, loginProvider));
                    if (!linkResult.Succeeded)
                    {
                        result.Status = ResultStatusEnum.Failed;
                        foreach (var error in linkResult.Errors)
                            result.Errors.Add(new Error("User", error.Description));
                        return Results.Ok(result);
                    }

                    isNewUser = true;
                }
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                result.Status = ResultStatusEnum.IsLockedOut;
                return Results.Ok(result);
            }

            // Use Google profile photo when the user has no avatar yet (don't overwrite a custom upload).
            if (string.IsNullOrWhiteSpace(user.Avatar) && !string.IsNullOrWhiteSpace(payload.Picture))
            {
                var savedAvatar = await TrySaveGoogleAvatarAsync(payload.Picture, _logger);
                if (!string.IsNullOrWhiteSpace(savedAvatar))
                {
                    user.Avatar = savedAvatar;
                    await _userManager.UpdateAsync(user);
                }
            }

            if (isNewUser)
            {
                try
                {
                    await _adminNotificationService.NotifyAsync(AdminNotificationEvent.NewCustomer, _sharedlocalizer["AdminEmailNewCustomerGoogleSubject"].Value, [
                        (_sharedlocalizer["AdminLabelName"].Value, user.Name ?? "-"),
                        (_sharedlocalizer["AdminLabelEmail"].Value, user.Email ?? "-"),
                        (_sharedlocalizer["AdminLabelPhone"].Value, user.PhoneNumber ?? "-"),
                        (_sharedlocalizer["AdminLabelUserId"].Value, user.Id.ToString()),
                    ]);
                    await _customerNotificationService.NotifyAsync(CustomerNotificationEvent.Welcome, new CustomerNotificationPayload
                    {
                        ToEmail = user.Email,
                        ToPhone = user.PhoneNumber,
                        CustomerName = user.Name,
                        UserId = user.Id,
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send notifications for Google signup user {UserId}", user.Id);
                }
            }

            DateTime expireDate = model.RememberMe ? DateTime.UtcNow.AddMonths(6) : DateTime.UtcNow.AddHours(3);
            var token = tokenService.CreateToken(user, expireDate);
            var roles = await _userManager.GetRolesAsync(user);

            result.Data = new UserModel
            {
                Id = user.Id,
                Name = user.Name,
                UserName = user.UserName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Avatar = user.Avatar,
                DefaultLanguage = user.DefaultLanguage,
                DefaultTheme = user.DefaultTheme,
                Roles = roles,
                AccessToken = token,
                AccessTokenExpires = expireDate,
            };
            return Results.Ok(result);
        }

        private sealed class GoogleIdTokenProfile
        {
            public string Subject { get; init; } = string.Empty;
            public string Email { get; init; } = string.Empty;
            public bool EmailVerified { get; init; }
            public string? Name { get; init; }
            public string? Picture { get; init; }
        }

        private static async Task<GoogleIdTokenProfile> ValidateGoogleIdTokenDirectAsync(
            string idToken,
            string googleClientId)
        {
            var googlePayload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { googleClientId },
                });

            return new GoogleIdTokenProfile
            {
                Subject = googlePayload.Subject,
                Email = googlePayload.Email ?? string.Empty,
                EmailVerified = googlePayload.EmailVerified,
                Name = googlePayload.Name,
                Picture = googlePayload.Picture,
            };
        }

        /// <summary>
        /// Validates a Google ID token using JWKS from a proxy URL (e.g. Cloudflare Worker),
        /// avoiding a direct call to www.googleapis.com from restricted regions.
        /// </summary>
        private static async Task<GoogleIdTokenProfile?> ValidateGoogleIdTokenFromJwksAsync(
            string idToken,
            string googleClientId,
            string jwksUrl,
            ILogger logger)
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            using var response = await http.GetAsync(jwksUrl);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Google JWKS proxy returned {Status} from {Url}",
                    (int)response.StatusCode,
                    jwksUrl);
                return null;
            }

            var jwksJson = await response.Content.ReadAsStringAsync();
            var jwks = new JsonWebKeySet(jwksJson);

            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuers = new[] { "https://accounts.google.com", "accounts.google.com" },
                ValidateAudience = true,
                ValidAudience = googleClientId,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = jwks.GetSigningKeys(),
                ClockSkew = TimeSpan.FromMinutes(2),
            };

            var handler = new JwtSecurityTokenHandler();
            var principal = handler.ValidateToken(idToken, parameters, out _);

            var subject = principal.FindFirst("sub")?.Value
                ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = principal.FindFirst("email")?.Value
                ?? principal.FindFirst(ClaimTypes.Email)?.Value;
            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email))
                return null;

            var emailVerifiedClaim = principal.FindFirst("email_verified")?.Value;
            var emailVerified = emailVerifiedClaim == "true"
                || emailVerifiedClaim == "True"
                || (bool.TryParse(emailVerifiedClaim, out var parsed) && parsed);

            return new GoogleIdTokenProfile
            {
                Subject = subject,
                Email = email,
                EmailVerified = emailVerified,
                Name = principal.FindFirst("name")?.Value
                    ?? principal.FindFirst(ClaimTypes.Name)?.Value,
                Picture = principal.FindFirst("picture")?.Value,
            };
        }

        /// <summary>
        /// Downloads a Google profile picture and stores it under images/avatar.
        /// Returns the saved file name (fits Avatar max length 50), or null on failure.
        /// </summary>
        private static async Task<string?> TrySaveGoogleAvatarAsync(
            string pictureUrl,
            ILogger logger)
        {
            try
            {
                // Prefer a larger size when Google returns the default small thumbnail.
                var downloadUrl = System.Text.RegularExpressions.Regex.Replace(
                    pictureUrl,
                    @"=s\d+-c",
                    "=s256-c");

                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                using var response = await http.GetAsync(downloadUrl);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning(
                        "Google avatar download failed with status {Status} for {Url}",
                        (int)response.StatusCode,
                        downloadUrl);
                    return null;
                }

                var bytes = await response.Content.ReadAsByteArrayAsync();
                if (bytes.Length == 0 || bytes.Length > 5 * 1024 * 1024)
                    return null;

                var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
                var ext = contentType switch
                {
                    "image/png" => "png",
                    "image/webp" => "webp",
                    "image/gif" => "gif",
                    _ => "jpg",
                };

                // Guid N-format (32) + '.' + ext keeps filename under Avatar max length (50).
                var fileName = $"{Guid.NewGuid():N}.{ext}";
                var avatarDir = HydraHelper.GetAvatarDirectory();
                Directory.CreateDirectory(avatarDir);
                await File.WriteAllBytesAsync(Path.Combine(avatarDir, fileName), bytes);
                return fileName;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to save Google profile picture from {Url}", pictureUrl);
                return null;
            }
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="user"></param>
        /// <returns></returns>
        public static async Task<IResult> RefreshToken(
            ITokenService tokenService,
            UserManager<User> _userManager,
            ClaimsPrincipal userPrincipal,
            IStringLocalizer<SharedResource> _sharedlocalizer)
        {
            var result = new Result<UserModel>();
            var userIdentity = userPrincipal.GetUserId();

            if (userIdentity == null)
            {
                result.Message = _sharedlocalizer["UserIdentityNotFound"];
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return Results.Ok(result);
            }

            var user = await _userManager.FindByIdAsync(userIdentity.ToString());
            if (user == null)
            {
                result.Message = _sharedlocalizer["UserIdentityNotFound"];
                result.Status = ResultStatusEnum.NotFound;
                return Results.Ok(result);
            }

            // Re-issue with a fresh lifetime matching the original token window
            // (3h normal login vs ~6 months RememberMe), instead of reusing the old exp.
            var expireDate = GetRefreshedExpireDate(userPrincipal);
            var token = tokenService.CreateToken(user, expireDate);

            result.Data = new UserModel
            {
                AccessToken = token,
                AccessTokenExpires = expireDate,
            };
            return Results.Ok(result);
        }

        /// <summary>
        /// Computes a new absolute expiry from the original JWT lifetime (iat→exp).
        /// Falls back to 3 hours when claims are missing.
        /// </summary>
        private static DateTime GetRefreshedExpireDate(ClaimsPrincipal userPrincipal)
        {
            var expClaim = userPrincipal.FindFirst(JwtRegisteredClaimNames.Exp)?.Value
                ?? userPrincipal.FindFirst("exp")?.Value;
            var iatClaim = userPrincipal.FindFirst(JwtRegisteredClaimNames.Iat)?.Value
                ?? userPrincipal.FindFirst("iat")?.Value;

            if (expClaim != null
                && iatClaim != null
                && long.TryParse(expClaim, out var expUnix)
                && long.TryParse(iatClaim, out var iatUnix)
                && expUnix > iatUnix)
            {
                var originalLifetime = TimeSpan.FromSeconds(expUnix - iatUnix);
                if (originalLifetime < TimeSpan.FromHours(3))
                    originalLifetime = TimeSpan.FromHours(3);
                if (originalLifetime > TimeSpan.FromDays(183))
                    originalLifetime = TimeSpan.FromDays(183);

                return DateTime.UtcNow.Add(originalLifetime);
            }

            return DateTime.UtcNow.AddHours(3);
        }

        /// <summary>
        /// Retrieves the set of permissions assigned to the currently authenticated user.
        /// </summary>
        /// <remarks>If the user identity cannot be determined from <paramref name="userPrincipal"/>, the
        /// result will indicate an error. The returned result may also contain error information if an exception occurs
        /// during permission retrieval.</remarks>
        /// <param name="permission">An implementation of the permission checker used to retrieve user permissions.</param>
        /// <param name="userPrincipal">The claims principal representing the current user. Must not be null and must contain a valid user
        /// identifier.</param>
        /// <returns>An <see cref="IResult"/> containing the user's permissions if the user is authenticated and found;
        /// otherwise, a result indicating an error or exception.</returns>
        public static IResult GetPermissionsOfCurrentUser(
            IPermissionChecker permission,
            ClaimsPrincipal userPrincipal,
            IStringLocalizer<SharedResource> _sharedlocalizer)
        {
            var result = new Result();

            var userIdentity = userPrincipal.GetUserId();

            if (userIdentity == null)
            {
                result.Message = _sharedlocalizer["UserIdentityNotFound"];
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return Results.Ok(result);

            }

            var userPermissions = permission.GetPermissionsOfUser(userIdentity);

            return Results.Ok(userPermissions);

        }

        /// <summary>
        /// Retrieves the set of permissions for the current user using the specified permission checker.
        /// </summary>
        /// <param name="permission">An implementation of <see cref="IPermissionChecker"/> used to obtain the user's permissions. Cannot be null.</param>
        /// <returns>An <see cref="IResult"/> containing the user's permissions if successful; otherwise, a bad request result if
        /// an error occurs.</returns>
        public static IResult GetPermissions(
            IPermissionChecker permission)
        {
            var result = new Result();
            var userPermissions = permission.GetPermissions();

            return Results.Ok(userPermissions);
        }

        public static async Task<IResult> SignOutHandler(
            SignInManager<User> _signInManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger)
        {
            var result = new AccountResult();
            await _signInManager.SignOutAsync();
            _logger.LogInformation(_sharedlocalizer["The user logged out."]);
            result.Status = AccountStatusEnum.Succeeded;
            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="user"></param>
        /// <returns></returns>
        public static async Task<IResult> GetCurrentUserHandler(
            ClaimsPrincipal userClaim, UserManager<User> _userManager)
        {
            var userId = userClaim.GetUserId();

            var user = await _userManager.FindByIdAsync(userId.ToString());
            var userModel = new UserModel()
            {
                UserName = user.UserName,
                Email = user.Email,
                Name = user.Name,
                PhoneNumber = user.PhoneNumber,
                Avatar = user.Avatar
            };
            return Results.Ok(userModel);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_userManager"></param>
        /// <param name="userClaim"></param>
        /// <param name="userModel"></param>
        /// <returns></returns>
        public static async Task<IResult> UpdateCurrentUserHandler(
            ITokenService tokenService, UserManager<User> _userManager,
            ClaimsPrincipal userClaim, IUserService userService, UserModel userModel)
        {
            var result = new Result<UserModel>();
            var userId = userClaim.GetUserId();

            Console.WriteLine($"[userId] : {userId}");

            var user = await _userManager.FindByIdAsync(userId.ToString());

            user.Name = userModel.Name;
            user.UserName = userModel.UserName;
            user.Email = userModel.Email;
            user.PhoneNumber = userModel.PhoneNumber;

            var saveFileResult = userService.SaveAvatarFile(userModel.AvatarFile, user.Avatar);

            Console.WriteLine($"[saveFileResult] : {saveFileResult.Succeeded}");
            if (saveFileResult.Succeeded)
            {
                user.Avatar = saveFileResult.Data;
            }
            userModel.Avatar = user.Avatar;

            Console.WriteLine($"[UpdateAsync] : {user.Avatar}");
            var identityResult = await _userManager.UpdateAsync(user);

            Console.WriteLine($"[UpdateAsync] : Finished");

            result.Data = userModel;

            return Results.Ok(result);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="user"></param>
        /// <returns></returns>
        public static async Task<IResult> GetDefaultLanguageHandler(
            ClaimsPrincipal userClaim, UserManager<User> _userManager)
        {
            var userId = userClaim.GetUserId();
            var user = await _userManager.FindByIdAsync(userId.ToString());

            return Results.Ok(user.DefaultLanguage);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="defaultLanguage"></param>
        /// <param name="_userManager"></param>
        /// <param name="userClaim"></param>
        /// <returns></returns>
        public static async Task<IResult> SetDefaultLanguageHandler(LanguageType defaultLanguage, UserManager<User> _userManager,
            ClaimsPrincipal userClaim)
        {
            var userId = userClaim.GetUserId();

            var user = await _userManager.FindByIdAsync(userId.ToString());
            user.DefaultLanguage = defaultLanguage;
            var result = await _userManager.UpdateAsync(user);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="user"></param>
        /// <returns></returns>
        public static async Task<IResult> GetDefaultThemeHandler(
            ClaimsPrincipal userClaim, UserManager<User> _userManager)
        {
            var userId = userClaim.GetUserId();
         
            var user = await _userManager.FindByIdAsync(userId.ToString());

            return Results.Ok(user.DefaultTheme);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="defaultTheme"></param>
        /// <param name="_userManager"></param>
        /// <param name="userClaim"></param>
        /// <returns></returns>
        public static async Task<IResult> SetDefaultThemeHandler(ThemeType defaultTheme, UserManager<User> _userManager,
            ClaimsPrincipal userClaim)
        {
            var userId = userClaim.GetUserId();
      
            var user = await _userManager.FindByIdAsync(userId.ToString());
            user.DefaultTheme = defaultTheme;
            var result = await _userManager.UpdateAsync(user);

            return Results.Ok(result);
        }

        public static async Task<IResult> ConfirmEmailHandler(UserManager<User> _userManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, string userId, string code, string returnUrl)
        {
            if (userId == null || code == null)
            {
                _logger.LogWarning(_sharedlocalizer["Input data are invalid.; Requested By: "] + userId);
                return Results.Redirect(returnUrl + "&status=error");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                _logger.LogWarning(_sharedlocalizer["Input data are invalid.; Requested By: "] + userId);
                return Results.Redirect(returnUrl + "&status=error");
            }
            _logger.LogInformation(_sharedlocalizer["User confirmed the code.; Requested By: {0}"], userId);
            var result = await _userManager.ConfirmEmailAsync(user, code);
            return Results.Redirect(returnUrl + "&status" + (result.Succeeded ? "succeeded" : "error"));
        }


        public static async Task<IResult> ChangePasswordHandler(UserManager<User> _userManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger,
             ICustomerNotificationService _customerNotificationService,
             ClaimsPrincipal userClaim, ChangePasswordModel model)
        {

            var result = new AccountResult();
            if (MiniValidator.TryValidate(model, out var errors))
            {
                var userId = userClaim.GetUserId();
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null || !(await _userManager.IsEmailConfirmedAsync(user)))
                {
                    // Don't reveal that the user does not exist or is not confirmed
                    result.Status = AccountStatusEnum.Failed;
                    return Results.Ok(result);
                }

                var identityResult = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);

                if (identityResult.Succeeded)
                {
                    _logger.LogWarning(_sharedlocalizer["PasswordChangeSucceeded"], user.Email);
                    await _customerNotificationService.NotifyAsync(CustomerNotificationEvent.PasswordChanged, new CustomerNotificationPayload
                    {
                        ToEmail = user.Email,
                        ToPhone = user.PhoneNumber,
                        CustomerName = user.Name,
                        UserId = user.Id,
                    });
                    return Results.Ok(identityResult);
                }
                else
                {
                    _logger.LogWarning(_sharedlocalizer["PasswordChangeFailed"], user.Email);
                    return Results.Ok(identityResult);
                }
            }

            // If we got this far, something failed, redisplay form
            return Results.Ok(errors);
        }

        public static async Task<IResult> AddPasswordHandler(UserManager<User> _userManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, ClaimsPrincipal userClaim, AddPasswordModel addPasswordModel)
        {

            var result = new AccountResult();
            if (MiniValidator.TryValidate(addPasswordModel, out var errors))
            {
                var userId = userClaim.GetUserId();
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                {
                    // Don't reveal that the user does not exist or is not confirmed
                    result.Status = AccountStatusEnum.Failed;
                    return Results.Ok(result);
                }
                var hasPassword = await _userManager.HasPasswordAsync(user);
                if (hasPassword)
                {
                    // Don't reveal that the user does not exist or is not confirmed
                    result.Status = AccountStatusEnum.Failed;
                    return Results.Ok(result);

                }

                var addPasswordResult = await _userManager.AddPasswordAsync(user, addPasswordModel.Password);

                if (addPasswordResult.Succeeded)
                {
                    var setEmailResult = await _userManager.SetEmailAsync(user, addPasswordModel.Email);
                    if (setEmailResult.Succeeded)
                    {
                        _logger.LogWarning(_sharedlocalizer["PasswordChangeSucceeded"], user.Email);
                        return Results.Ok(addPasswordResult);
                    }
                }
                else
                {
                    _logger.LogWarning(_sharedlocalizer["PasswordChangeFailed"], user.Email);
                    return Results.Ok(addPasswordResult);
                }
            }

            // If we got this far, something failed, redisplay form
            return Results.Ok(errors);
        }

        public static async Task<IResult> HasPasswordHandler(UserManager<User> _userManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, ClaimsPrincipal userClaim)
        {

            var result = new Result<bool>();
            var userId = userClaim.GetUserId();
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                // Don't reveal that the user does not exist or is not confirmed
                result.Status = ResultStatusEnum.Failed;
                return Results.Ok(result);
            }

            var hasPassword = await _userManager.HasPasswordAsync(user);
            result.Data = hasPassword;
            return Results.Ok(result);

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_userManager"></param>
        /// <param name="context"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <param name="_emailSender"></param>
        /// <param name="model"></param>
        /// <returns></returns>
        public static async Task<IResult> ForgotPasswordHandler(UserManager<User> _userManager,
            IConfiguration configuration,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger,
             IEmailService _emailSender, [FromBody] ForgotPasswordModel model)
        {
            var result = new Result<bool>();
            if (MiniValidator.TryValidate(model, out var errors))
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                // Always return success to avoid revealing whether the email exists
                if (user == null)
                {
                    return Results.Ok(result);
                }

                if (_userManager.Options.SignIn.RequireConfirmedEmail &&
                    !(await _userManager.IsEmailConfirmedAsync(user)))
                {
                    return Results.Ok(result);
                }

                var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

                var frontUrl = (configuration["CoreOrigin:Url"] ?? "http://localhost:3000").TrimEnd('/');
                var callbackUrl =
                    $"{frontUrl}/reset-password?email={Uri.EscapeDataString(model.Email)}&token={Uri.EscapeDataString(code)}";

                var emailRequest = new EmailMessage
                {
                    Subject = "Reset Password",
                    Content =
                        $"Please reset your password by clicking this link: <a href='{callbackUrl}'>Reset Password</a>"
                };
                emailRequest.ToAddresses.Add(new EmailAddress() { Address = model.Email });
                try
                {
                    _emailSender.Send(emailRequest);

                    return Results.Ok(result);
                }
                catch (Exception e)
                {
                    _logger.LogError(e.InnerException + "_" + e.Message);
                    result.Status = ResultStatusEnum.Failed;
                    result.Errors.Add(new Error()
                    {
                        Description = _sharedlocalizer["RequireConfirmedEmailFailed"],
                        Property = nameof(model.Email)
                    });
                    return Results.Ok(result);
                }


            }
            result.Status = ResultStatusEnum.InvalidValidation;
            result.Errors.AddRange(errors.Select(x => new Error() { Description = x.Value.ToString() }));
            // If we got this far, something failed, redisplay form
            _logger.LogWarning(_sharedlocalizer["Input data are invalid.; Requested By: "] + model.Email);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_userManager"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <param name="model"></param>
        /// <returns></returns>
        public static async Task<IResult> ResetPasswordHandler(UserManager<User> _userManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, [FromBody] ResetPasswordModel model)
        {
            var result = new AccountResult
            {
                Errors = new List<string>()
            };

            if (!MiniValidator.TryValidate(model, out var errors))
            {
                _logger.LogWarning(_sharedlocalizer["Input data are invalid.; Requested By: "] + model.Email);
                result.Status = AccountStatusEnum.Invalid;
                result.Errors.AddRange(errors.SelectMany(x => x.Value));
                return Results.Ok(result);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                _logger.LogWarning(_sharedlocalizer["Input data are invalid.; Requested By: "] + model.Email);
                result.Status = AccountStatusEnum.Failed;
                result.Errors.Add("Invalid reset link or email.");
                return Results.Ok(result);
            }

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));
            }
            catch (Exception)
            {
                result.Status = AccountStatusEnum.InvalidCode;
                result.Errors.Add("Invalid or expired reset token.");
                return Results.Ok(result);
            }

            var resetPasswordResult = await _userManager.ResetPasswordAsync(user, decodedToken, model.NewPassword);
            if (resetPasswordResult.Succeeded)
            {
                result.Status = AccountStatusEnum.Succeeded;
                return Results.Ok(result);
            }

            _logger.LogError(_sharedlocalizer["{0} action does not Succeeded"], "ResetPasswordAsync");
            result.Status = AccountStatusEnum.Failed;
            result.Errors.AddRange(resetPasswordResult.Errors.Select(e => e.Description));
            if (result.Errors.Count == 0)
            {
                result.Errors.Add(string.Format(_sharedlocalizer["{0} action does not Succeeded"], "ResetPasswordAsync"));
            }
            return Results.Ok(result);
        }


        public static async Task<IResult> GetTwoFactorProvidersAsyncHandler(UserManager<User> _userManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, SignInManager<User> _signInManager)
        {
            var result = new AccountResult();
            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user == null)
            {
                _logger.LogWarning(_sharedlocalizer["Input data are invalid.; Requested By: "] + user.Email);
                result.Status = AccountStatusEnum.Failed;
                return Results.Ok(result);
            }

            var userFactors = await _userManager.GetValidTwoFactorProvidersAsync(user);
            var factorOptions = userFactors.Select(purpose => new SelectListItem { Text = purpose, Value = purpose })
                .ToList();
            return Results.Ok(new SendCodeModel
            { Providers = factorOptions });
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_userManager"></param>
        /// <param name="_signInManager"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <param name="_emailSender"></param>
        /// <param name="_smsSender"></param>
        /// <param name="model"></param>
        /// <returns></returns>
        public static async Task<IResult> SendCodeHandler(UserManager<User> _userManager, SignInManager<User> _signInManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, IEmailService _emailSender, ISmsService _smsSender, [FromBody] SendCodeModel model)
        {
            var result = new AccountResult();
            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (MiniValidator.TryValidate(model, out var errors))
            {
                _logger.LogError(_sharedlocalizer["Input data are invalid.; Requested By: "] + user ?? user.Email);
                result.Status = AccountStatusEnum.Invalid;
                result.Errors.Add("");

                return Results.Ok(result);
            }

            if (user == null)
            {
                _logger.LogError(_sharedlocalizer["User not found.;"]);
                result.Status = AccountStatusEnum.Failed;
                result.Errors.Add(_sharedlocalizer["User not found.; "]);

                return Results.NotFound(result);
            }

            if (model.SelectedProvider == "Authenticator")
            {
                // The following code protects for brute force attacks against the two factor codes.
                // If a user enters incorrect codes for a specified amount of time then the user account
                // will be locked out for a specified amount of time.
                result.Status = AccountStatusEnum.RequiresTwoFactor;
                return Results.Ok(result);
            }

            // Generate the token and send it
            var code = await _userManager.GenerateTwoFactorTokenAsync(user, model.SelectedProvider);
            if (string.IsNullOrWhiteSpace(code))
            {
                _logger.LogError(_sharedlocalizer["Token generator returned null.; Requested By: {0}"], user.Email);
                result.Status = AccountStatusEnum.Failed;
                result.Errors.Add(string.Format(_sharedlocalizer["Token generator returned null.; Requested By: {0}"], user.Email));

                return Results.Ok(result);
            }

            var message = _sharedlocalizer["Your security code is: "] + code;
            if (model.SelectedProvider == "Email")
            {
                var emailRequest = new EmailMessage()
                {
                    Subject = _sharedlocalizer["Security Code"],
                    Content = message
                };
                emailRequest.ToAddresses.Add(new EmailAddress() { Address = await _userManager.GetEmailAsync(user) });
                try
                {
                    if (_emailSender.IsEnabled())
                    {
                        _emailSender.Send(emailRequest);
                        result.Status = AccountStatusEnum.Succeeded;
                        return Results.Ok(result);
                    }
                }
                catch (Exception e)
                {
                    _logger.LogError(e.InnerException + "_" + e.Message);
                    result.Errors.Add(_sharedlocalizer["Send email action throws an error"]);
                    return Results.Ok(result);
                }
            }
            else if (model.SelectedProvider == "Phone")
            {
                if (_smsSender.IsEnabled())
                {
                    var smsRequest = new SmsMessage();
                    smsRequest.ToNumbers.Add(await _userManager.GetPhoneNumberAsync(user));
                    smsRequest.Text = message;
                    try
                    {
                        _smsSender.Send(smsRequest);

                        result.Status = AccountStatusEnum.Succeeded;
                        return Results.Ok(result);
                    }
                    catch (Exception e)
                    {
                        _logger.LogError(e.InnerException + "_" + e.Message);
                        result.Errors.Add(_sharedlocalizer["Send sms action throws an error"]);
                        return Results.Ok(result);
                    }
                }
            }

            _logger.LogError(_sharedlocalizer["The operation failed.; Requested By: {0}"], user.Email);
            result.Status = AccountStatusEnum.Failed;
            result.Errors.Add(string.Format(_sharedlocalizer["The operation failed.; Requested By: {0}"], user.Email));

            return Results.Ok(result);
        }

        /// <summary>
        /// If Two Factor Authenticator is enabled, the user have to enter 6 digits code by authenticator app
        /// </summary>
        /// <param name="_signInManager"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <param name="user"></param>
        /// <param name="model"></param>
        /// <returns></returns>

        public static async Task<IResult> VerifyAuthenticatorCodeHandler(SignInManager<User> _signInManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, ClaimsPrincipal user, [FromBody] VerifyAuthenticatorCodeModel model)
        {
            var result = new AccountResult();
            if (MiniValidator.TryValidate(model, out var errors))
            {
                _logger.LogError(_sharedlocalizer["Input data are invalid.; Requested By: "] + user.GetIdentityName());
                result.Status = AccountStatusEnum.Invalid;
                result.Errors.Add("");

                return Results.Ok(result);
            }
            var signInResult =
              await _signInManager.TwoFactorAuthenticatorSignInAsync(model.Code, model.RememberMe,
                  model.RememberBrowser);
            if (signInResult.Succeeded)
            {
                result.Status = AccountStatusEnum.Succeeded;
                return Results.Ok(result);
            }

            if (signInResult.IsLockedOut)
            {
                _logger.LogWarning(7, _sharedlocalizer["User account locked out..; Requested By: {0}"], user.GetIdentityName());

                result.Status = AccountStatusEnum.IsLockedOut;
                return Results.Ok(result);
            }
            else
            {
                _logger.LogWarning(_sharedlocalizer["Code is invalid.; Requested By: {0}"], user.GetIdentityName());
                result.Status = AccountStatusEnum.InvalidCode;

                return Results.Ok(result);
            }
        }

        /// <summary>
        /// If Two Factor is enabled, the user have to enter code which was sent them by email or sms
        /// </summary>
        /// <param name="_signInManager"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <param name="model"></param>
        /// <returns></returns>

        public static async Task<IResult> VerifyCodeHandler(SignInManager<User> _signInManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, [FromBody] VerifyCodeModel model)
        {
            var result = new AccountResult();
            if (MiniValidator.TryValidate(model, out var errors))
            {
                _logger.LogError(_sharedlocalizer["Input data are invalid.;"]);
                result.Status = AccountStatusEnum.Invalid;
                result.Errors.Add("");

                return Results.Ok(result);
            }

            // The following code protects for brute force attacks against the two factor codes.
            // If a user enters incorrect codes for a specified amount of time then the user account
            // will be locked out for a specified amount of time.
            var signInResult = await _signInManager.TwoFactorSignInAsync(model.Provider, model.Code, model.RememberMe,
                model.RememberBrowser);
            if (signInResult.Succeeded)
            {
                result.Status = AccountStatusEnum.Succeeded;
                return Results.Ok(result);
            }

            if (signInResult.IsLockedOut)
            {
                result.Status = AccountStatusEnum.IsLockedOut;
                return Results.Ok(result);
            }
            else
            {
                result.Status = AccountStatusEnum.InvalidCode;
                return Results.Ok(result);
            }
        }

        /// <summary>
        /// The user can login by Two Factor Recovery code 
        /// </summary>
        /// <param name="_signInManager"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <param name="model"></param>
        /// <returns></returns>
        public static async Task<IResult> UseRecoveryCodeHandler(SignInManager<User> _signInManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, [FromBody] UseRecoveryCodeModel model)
        {
            var result = new AccountResult();
            if (MiniValidator.TryValidate(model, out var errors))
            {
                _logger.LogError(_sharedlocalizer["Input data are invalid.;"]);
                result.Status = AccountStatusEnum.Invalid;
                result.Errors.Add("");

                return Results.Ok(result);
            }

            var signInResult = await _signInManager.TwoFactorRecoveryCodeSignInAsync(model.Code);
            if (signInResult.Succeeded)
            {
                result.Status = AccountStatusEnum.Succeeded;
                return Results.Ok(result);
            }
            else
            {
                result.Status = AccountStatusEnum.InvalidCode;
                return Results.Ok(result);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_signInManager"></param>
        /// <param name="context"></param>
        /// <param name="provider"></param>
        /// <param name="returnUrl"></param>
        /// <returns></returns>
        public static IResult ExternalLogin(SignInManager<User> _signInManager, HttpContext context, string provider, string? returnUrl = null)
        {
            // Request a redirect to the external login provider.

            var redirectUrl = HydraHelper.GetCurrentDomain(context) + $"ExternalLoginCallback/Account?ReturnUrl={returnUrl}";

            var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return Results.Challenge(properties);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_signInManager"></param>
        /// <param name="context"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <param name="returnUrl"></param>
        /// <param name="remoteError"></param>
        /// <returns></returns>
        public static async Task<IResult> ExternalLoginCallbackHandler(SignInManager<User> _signInManager,
            HttpContext context,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, string? returnUrl = null, string? remoteError = null)
        {
            var result = new AccountResult();
            if (remoteError != null)
            {
                result.Status = AccountStatusEnum.ErrorExternalProvider;
                _logger.LogError(_sharedlocalizer["Error from external provider: {0}"], remoteError);
                result.Errors.Add(string.Format(_sharedlocalizer["Error from external provider: {0}"], remoteError));
                return Results.Ok(result);
            }

            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
            {
                result.Status = AccountStatusEnum.NullExternalLoginInfo;
                _logger.LogError(_sharedlocalizer["Could not get info from an external provider"]);
                result.Errors.Add(_sharedlocalizer["Could not get info from an external provider"]);
                return Results.Ok(result);
            }

            // Sign in the user with this external login provider if the user already has a login.
            var externalLoginResult =
                await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey,
                    isPersistent: false);
            if (externalLoginResult.Succeeded)
            {
                // Update any authentication tokens if login succeeded
                await _signInManager.UpdateExternalAuthenticationTokensAsync(info);
                _logger.LogInformation(_sharedlocalizer["User logged in with {0} provider."], info.LoginProvider);
                result.Status = AccountStatusEnum.Succeeded;
                return Results.Ok(result);
            }

            if (externalLoginResult.RequiresTwoFactor)
            {
                result.Status = AccountStatusEnum.RequiresTwoFactor;
                return Results.Ok(result);
            }

            if (externalLoginResult.IsLockedOut)
            {
                result.Status = AccountStatusEnum.IsLockedOut;
                return Results.Ok(result);
            }
            else
            {
                // If the user does not have an account, then ask the user to create an account.e;

                var email = info.Principal.FindFirstValue(ClaimTypes.Email);

                _logger.LogWarning(_sharedlocalizer["Redirect the user {0} to ExternalLoginConfirmation"], email);

                var redirectUrl = HydraHelper.GetCurrentDomain(context) + $"ExternalLoginConfirmation/Account?email={email}";

                return Results.Redirect(redirectUrl, true);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_userManager"></param>
        /// <param name="_sharedlocalizer"></param>
        /// <param name="_logger"></param>
        /// <param name="_signInManager"></param>
        /// <param name="model"></param>
        /// <returns></returns>
        public static async Task<IResult> ExternalLoginConfirmationHandler(UserManager<User> _userManager,
            IStringLocalizer<SharedResource> _sharedlocalizer,
             ILogger<AccountHandler> _logger, SignInManager<User> _signInManager, [FromBody] ExternalLoginConfirmationModel model)
        {
            var result = new AccountResult();
            if (MiniValidator.TryValidate(model, out var errors))
            {
                // Get the information about the user from the external login provider
                var info = await _signInManager.GetExternalLoginInfoAsync();
                if (info == null)
                {
                    result.Status = AccountStatusEnum.ExternalLoginFailure;
                    _logger.LogError(_sharedlocalizer["External Login Failure for user: {0}"], model.Email);
                    return Results.Ok(result);
                }

                var user = new User { UserName = model.Email, Email = model.Email };
                var userManagerResult = await _userManager.CreateAsync(user);
                if (userManagerResult.Succeeded)
                {
                    userManagerResult = await _userManager.AddLoginAsync(user, info);
                    if (userManagerResult.Succeeded)
                    {
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        _logger.LogInformation(6,
                            _sharedlocalizer["User created an account using {0} provider; Requested By: {1}"], info.LoginProvider,
                            model.Email);
                        result.Status = AccountStatusEnum.Succeeded;
                        // Update any authentication tokens as well
                        await _signInManager.UpdateExternalAuthenticationTokensAsync(info);

                        return Results.Ok(result);
                    }
                }

                _logger.LogError(_sharedlocalizer["The user could not create a new account after external login.;"] + model.Email);
                result.Status = AccountStatusEnum.Failed;
                foreach (var error in userManagerResult.Errors)
                {
                    _logger.LogError(error.Description + "; Requested By: " + model.Email);
                    result.Errors.Add(error.Description);
                }

                return Results.Ok(result);
            }

            _logger.LogWarning(_sharedlocalizer["Input data are invalid.; Requested By: {0} "], model.Email);

            return Results.Ok(errors);
        }


    }
}
