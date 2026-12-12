using ei_back.Core.Application.UseCase.User;
using ei_back.Core.Application.UseCase.User.Dtos;
using ei_back.Core.Application.UseCase.User.Interfaces;
using ei_back.Core.Application.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace ei_back.UserInterface.Api
{
    [ApiController]
    [Route("api/user/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IRequestPasswordRecoveryUseCase _requestRecovery;
        private readonly IConfirmPasswordRecoveryUseCase _confirmRecovery;
        private readonly IRequestEmailVerificationUseCase _requestVerification;
        private readonly IConfirmEmailVerificationUseCase _confirmVerification;
        private readonly ISignInUseCase _signInUseCase;
        private readonly IRefreshTokenUseCase _refreshTokenUseCase;
        private readonly ILogoutUseCase _logoutUseCase;
        private readonly IChangePasswordUseCase _changePasswordUseCase;
        private readonly IGetUserIdUseCase _getUserIdUseCase;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IStringLocalizer<AuthController> _stringLocalizer;
        private readonly ILogger<AuthController> _logger;
        private readonly IWebHostEnvironment _environment;

        public AuthController(
            IRequestPasswordRecoveryUseCase requestRecovery,
            IConfirmPasswordRecoveryUseCase confirmRecovery,
            IRequestEmailVerificationUseCase requestVerification,
            IConfirmEmailVerificationUseCase confirmVerification,
            ISignInUseCase signInUseCase,
            IRefreshTokenUseCase refreshTokenUseCase,
            ILogoutUseCase logoutUseCase,
            IChangePasswordUseCase changePasswordUseCase,
            IGetUserIdUseCase getUserIdUseCase,
            IUnitOfWork unitOfWork,
            IStringLocalizer<AuthController> stringLocalizer,
            ILogger<AuthController> logger,
            IWebHostEnvironment environment)
        {
            _requestRecovery = requestRecovery;
            _confirmRecovery = confirmRecovery;
            _requestVerification = requestVerification;
            _confirmVerification = confirmVerification;
            _signInUseCase = signInUseCase;
            _refreshTokenUseCase = refreshTokenUseCase;
            _logoutUseCase = logoutUseCase;
            _changePasswordUseCase = changePasswordUseCase;
            _getUserIdUseCase = getUserIdUseCase;
            _unitOfWork = unitOfWork;
            _stringLocalizer = stringLocalizer;
            _logger = logger;
            _environment = environment;
        }

        /// <summary>Requests or resends an email ownership code</summary>
        /// <remarks>Anonymous. Generic acknowledgement; delivery and account eligibility are not disclosed.</remarks>
        [AllowAnonymous]
        [EnableRateLimiting("VerificationRequest")]
        [HttpPost("email-verification")]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> RequestEmailVerification(EmailCodeRequestDto request, CancellationToken cancellationToken)
        {
            await _requestVerification.Handler(request, cancellationToken);
            return Accepted();
        }

        /// <summary>Confirms email ownership with a six-digit code</summary>
        /// <remarks>Anonymous. Invalid, expired, exhausted and consumed codes return the same error. Does not sign in.</remarks>
        [AllowAnonymous]
        [EnableRateLimiting("VerificationConfirm")]
        [HttpPost("email-verification/confirm")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> ConfirmEmailVerification(ConfirmEmailVerificationRequestDto request, CancellationToken cancellationToken)
        {
            var result = await _confirmVerification.Handler(request, cancellationToken);
            return result == CodeConfirmationResult.Confirmed ? NoContent() : InvalidCode();
        }

        /// <summary>Requests a password recovery code for a verified email</summary>
        /// <remarks>Anonymous. Generic acknowledgement regardless of account eligibility, cooldown or delivery outcome.</remarks>
        [AllowAnonymous]
        [EnableRateLimiting("VerificationRequest")]
        [HttpPost("password-recovery")]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> RequestPasswordRecovery(EmailCodeRequestDto request, CancellationToken cancellationToken)
        {
            await _requestRecovery.Handler(request, cancellationToken);
            return Accepted();
        }

        /// <summary>Sets a new password using email and a six-digit recovery code</summary>
        /// <remarks>Anonymous. Consumes the code and revokes refresh tokens atomically. Does not sign in. Existing access tokens expire normally.</remarks>
        [AllowAnonymous]
        [EnableRateLimiting("VerificationConfirm")]
        [HttpPost("password-recovery/confirm")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> ConfirmPasswordRecovery(ConfirmPasswordRecoveryRequestDto request, CancellationToken cancellationToken)
        {
            var result = await _confirmRecovery.Handler(request, cancellationToken);
            return result == CodeConfirmationResult.Confirmed ? NoContent() : InvalidCode();
        }
        private BadRequestObjectResult InvalidCode() => BadRequest(new ei_back.Infrastructure.Exceptions.ExceptionResponse(
            StatusCodes.Status400BadRequest, "InvalidVerificationCode", "Invalid code for email.") { Code = "invalid_verification_code" });
        /// <summary>Signs in with email and password and establishes a browser session</summary>
        /// <remarks>
        /// Rate limited: 5 requests per minute sliding window (Login policy).
        ///
        /// Request body (LoginDtoRequest):
        ///   - Email (string, valid email address, required)
        ///   - Password (string, 4-50 characters, required)
        ///   - RememberMe (bool, optional, defaults to false)
        ///
        /// Response 200 (TokenDtoReponse):
        ///   - Authenticated (bool)
        ///   - Created (string, yyyy-MM-dd HH:mm:ss)
        ///   - Expiration (string, yyyy-MM-dd HH:mm:ss)
        ///   - AccessToken (string, JWT)
        ///   - Set-Cookie contains the HttpOnly refresh credential
        ///
        /// Response 403: Untrusted Origin, or correct password with unverified email (email_verification_required).
        /// Response 401: Invalid credentials.
        ///
        /// Supports both BCrypt and legacy SHA256 password hashing. Legacy
        /// passwords are automatically re-hashed to BCrypt on successful login.
        /// No authentication required (public endpoint).
        /// </remarks>
        [AllowAnonymous]
        [TrustedSessionOrigin]
        [EnableRateLimiting("Login")]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(TokenDtoReponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [Route("signin")]
        public async Task<IActionResult> Signin([FromBody] LoginDtoRequest loginDtoRequest, CancellationToken cancellationToken)
        {
            if (loginDtoRequest == null) return BadRequest(_stringLocalizer["AuthInvalidRequest"].Value);

            var token = await _signInUseCase.Handler(loginDtoRequest, cancellationToken);

            if (token == null) return Unauthorized();

            await _unitOfWork.CommitAsync(cancellationToken);

            _logger.LogInformation("API: Logged user - " + loginDtoRequest.Email);

            RefreshSessionCookie.Write(HttpContext, _environment, token);
            return Ok(token);
        }

        /// <summary>Restores a browser session and issues a fresh access JWT</summary>
        /// <remarks>
        /// Send the browser refresh cookie and a trusted Origin. No request body or Bearer token is required.
        /// A successful response rotates the refresh cookie. A concurrent rotation returns 409 without changing the cookie.
        /// Rate limited to 10 requests per minute per IP.
        /// </remarks>
        [AllowAnonymous]
        [TrustedSessionOrigin]
        [EnableRateLimiting("Refresh")]
        [HttpPost("refresh")]
        [ProducesResponseType(typeof(TokenDtoReponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
        {
            var token = await _refreshTokenUseCase.Handler(RefreshSessionCookie.Read(Request), cancellationToken);
            if (token == null)
                return Conflict();

            RefreshSessionCookie.Write(HttpContext, _environment, token);
            return Ok(token);
        }

        /// <summary>Revokes and clears the current browser refresh session</summary>
        /// <remarks>Idempotent. Send a trusted Origin. No request body or Bearer token is required.</remarks>
        [AllowAnonymous]
        [TrustedSessionOrigin]
        [EnableRateLimiting("Authenticated")]
        [HttpPost("logout")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> Logout(CancellationToken cancellationToken)
        {
            await _logoutUseCase.Handler(RefreshSessionCookie.Read(Request), cancellationToken);
            RefreshSessionCookie.Clear(HttpContext, _environment);
            return NoContent();
        }

        /// <summary>Changes the password for the authenticated user</summary>
        /// <remarks>
        /// Requires authentication. Roles: Admin, CommonUser, PremiumUser.
        ///
        /// Request body (PasswordDtoRequest):
        ///   - CurrentPassword (string, 4-50 characters, required)
        ///   - NewPassword (string, 4-50 characters, required)
        ///
        /// Response 200 (UserGetDtoResponse):
        ///   - Id (Guid)
        ///   - Email (string)
        ///
        /// Response 400: Wrong current password or invalid request.
        ///
        /// Supports both BCrypt and legacy SHA256 verification of the current
        /// password. The new password is always BCrypt-hashed.
        /// </remarks>
        [EnableRateLimiting("Authenticated")]
        [HttpPatch]
        [ProducesResponseType(typeof(UserGetDtoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [Authorize(Roles = "Admin, CommonUser, PremiumUser")]
        [Route("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] PasswordDtoRequest passwordDtoRequest)
        {
            if (passwordDtoRequest == null) return BadRequest(_stringLocalizer["AuthInvalidRequest"].Value);

            var userId = _getUserIdUseCase.Handler(User);
            var userChanged = await _changePasswordUseCase.Handler(userId, passwordDtoRequest);

            if (userChanged == null) return BadRequest();

            await _unitOfWork.CommitAsync();

            _logger.LogInformation("API: Password changed for user - " + userId);

            return Ok(userChanged);
        }
    }
}
