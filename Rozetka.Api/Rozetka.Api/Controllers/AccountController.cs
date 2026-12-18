using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rozetka.Api.Contracts.Account;
using Rozetka.Api.Extensions;
using Rozetka.Application.Account;
using Rozetka.Application.Account.Models;

namespace Rozetka.Api.Controllers
{
    /// <summary>
    /// Sign-in, registration, Google sign-in, password recovery and the current user's profile.
    /// Successful sign-in returns a JWT; send it as "Authorization: Bearer {token}".
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _accountService;

        public AccountController(IAccountService accountService)
        {
            _accountService = accountService;
        }

        /// <summary>
        /// Signs in with email and password. After 5 wrong passwords the account is locked for 15 minutes.
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
        {
            var token = await _accountService.LoginAsync(new LoginCommand(request.Email, request.Password), cancellationToken);
            return Ok(AuthResponse.From(token));
        }

        /// <summary>
        /// Registers a new buyer and signs them in.
        /// </summary>
        [HttpPost("register")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
        {
            var command = new RegisterCommand(
                request.Email,
                request.Password,
                request.FirstName,
                request.LastName,
                request.PhoneNumber);

            var token = await _accountService.RegisterAsync(command, cancellationToken);
            return Ok(AuthResponse.From(token));
        }

        /// <summary>
        /// Signs in with a Google OAuth access token from the client. The first sign-in creates a buyer account;
        /// an existing account with the same (verified) email gets the Google login linked.
        /// </summary>
        [HttpPost("google-login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<AuthResponse>> GoogleLogin([FromBody] GoogleLoginRequest request, CancellationToken cancellationToken)
        {
            var token = await _accountService.LoginWithGoogleAsync(new GoogleLoginCommand(request.Token), cancellationToken);
            return Ok(AuthResponse.From(token));
        }

        /// <summary>
        /// Sends a password reset link to the email. The answer is the same whether or not the email is registered.
        /// </summary>
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<MessageResponse>> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
        {
            await _accountService.ForgotPasswordAsync(new ForgotPasswordCommand(request.Email), cancellationToken);
            return Ok(new MessageResponse("Якщо такий email зареєстровано, на нього надіслано лист для відновлення пароля."));
        }

        /// <summary>
        /// Sets a new password using the email and token from the reset link.
        /// </summary>
        [HttpPost("reset-password")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<MessageResponse>> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
        {
            var command = new ResetPasswordCommand(request.Email, request.Token, request.Password);
            await _accountService.ResetPasswordAsync(command, cancellationToken);
            return Ok(new MessageResponse("Пароль успішно змінено."));
        }

        /// <summary>
        /// Returns the signed-in user's profile.
        /// </summary>
        [HttpGet("profile")]
        [Authorize]
        [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProfileResponse>> GetProfile(CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (userId is null)
            {
                return Unauthorized();
            }

            var profile = await _accountService.GetProfileAsync(userId.Value, cancellationToken);
            return Ok(ProfileResponse.From(profile));
        }

        /// <summary>
        /// Updates the signed-in user's name and phone number.
        /// </summary>
        [HttpPut("profile")]
        [Authorize]
        [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProfileResponse>> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (userId is null)
            {
                return Unauthorized();
            }

            var command = new UpdateProfileCommand(request.FirstName, request.LastName, request.PhoneNumber);
            var profile = await _accountService.UpdateProfileAsync(userId.Value, command, cancellationToken);
            return Ok(ProfileResponse.From(profile));
        }
    }
}
