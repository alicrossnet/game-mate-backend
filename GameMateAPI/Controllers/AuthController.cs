using GameMateAPI.Application.Services;
using GameMateAPI.DTOs.Request.Auth;
using GameMateAPI.DTOs.Response;
using GameMateAPI.DTOs.Response.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GameMateAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController(
    AuthService authService,
    ILogger<AuthController> logger) : GameMateAPIController
{
    [HttpPost("login")]
    [EnableRateLimiting("LoginPolicy")]
    public async Task<ActionResult<LoginResponseDto>> LoginAsync([FromBody] LoginRequestDto request)
    {
        if (request == null)
        {
            return BadRequest(new ErrorResponseDto("Request cannot be null"));
        }

        try
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new ErrorResponseDto("Username and password are required"));
            }

            var (success, token, message, user) =
                await authService.LoginAsync(request.Username, request.Password).ConfigureAwait(true);

            if (!success)
            {
                logger.LogWarning("Login failed for user {Username}: {Message}", request.Username, message);
                return Unauthorized(new ErrorResponseDto(message));
            }

            return Ok(new LoginResponseDto
            {
                Success = true,
                Token = token,
                Message = message,
                User = user,
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during login for user {Username}", request.Username);
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponseDto("An error occurred while processing your request"));
        }
    }

    [HttpPost("email/confirm")]
    public async Task<ActionResult<SuccessResponseDto>> ConfirmEmailAsync([FromBody] ConfirmEmailRequestDto request)
    {
        if (request == null)
        {
            return BadRequest(new ErrorResponseDto("Request cannot be null"));
        }

        try
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Token))
            {
                return BadRequest(new ErrorResponseDto("Email and token are required"));
            }

            var (success, message) = await authService.ConfirmEmailAsync(request.Email, request.Token).ConfigureAwait(true);

            return success
                ? Ok(new SuccessResponseDto(message))
                : BadRequest(new ErrorResponseDto(message));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while confirming email for {Email}", request.Email);
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponseDto("An error occurred while processing your request"));
        }
    }

    [HttpPut("password/{userId}")]
    [Authorize]
    public async Task<ActionResult<SuccessResponseDto>> ChangePasswordAsync([FromRoute] Guid userId, [FromBody] ChangePasswordRequestDto request)
    {
        if (request == null)
        {
            return BadRequest(new ErrorResponseDto("Request cannot be null"));
        }

        try
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return BadRequest(new ErrorResponseDto("Current password and new password are required"));
            }

            if (request.NewPassword != request.ConfirmPassword)
            {
                return BadRequest(new ErrorResponseDto("New password and confirm password do not match"));
            }

            if (userId == Guid.Empty)
            {
                return BadRequest(new ErrorResponseDto("User ID is required"));
            }

            var (success, message) = await authService.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword).ConfigureAwait(true);

            return success
                ? Ok(new SuccessResponseDto(message))
                : BadRequest(new ErrorResponseDto(message));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while changing password for user {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponseDto("An error occurred while processing your request"));
        }
    }

    [HttpPost("password/forgot")]
    [EnableRateLimiting("PasswordResetPolicy")]
    public async Task<ActionResult<SuccessResponseDto>> ForgotPasswordAsync([FromBody] ForgotPasswordRequestDto request)
    {
        if (request == null)
        {
            return BadRequest(new ErrorResponseDto("Request cannot be null"));
        }

        try
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest(new ErrorResponseDto("Email is required"));
            }

            await authService.ForgotPasswordAsync(request.Email).ConfigureAwait(true);

            // Always return success for security - don't reveal if email exists
            return Ok(new SuccessResponseDto("If your email is registered in our system, you will receive password reset instructions shortly."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while processing forgot password for {Email}", request.Email);
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponseDto("An error occurred while processing your request"));
        }
    }

    [HttpPost("password/reset")]
    [EnableRateLimiting("PasswordResetPolicy")]
    public async Task<ActionResult<SuccessResponseDto>> ResetPasswordAsync([FromBody] ResetPasswordRequestDto request)
    {
        if (request == null)
        {
            return BadRequest(new ErrorResponseDto("Request cannot be null"));
        }

        try
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
           string.IsNullOrWhiteSpace(request.Token) ||
           string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return BadRequest(new ErrorResponseDto("Email, token, and new password are required"));
            }

            if (request.NewPassword != request.ConfirmPassword)
            {
                return BadRequest(new ErrorResponseDto("New password and confirm password do not match"));
            }

            var (success, message) = await authService.ResetPasswordAsync(request.Email, request.Token, request.NewPassword).ConfigureAwait(true);

            return success
                ? Ok(new SuccessResponseDto(message))
                : BadRequest(new ErrorResponseDto(message));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while resetting password for {Email}", request.Email);
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponseDto("An error occurred while processing your request"));
        }
    }

    [HttpPost("email/resend-confirmation")]
    public async Task<ActionResult<SuccessResponseDto>> ResendConfirmationEmailAsync([FromBody] ResendConfirmationRequestDto request)
    {
        if (request == null)
        {
            return BadRequest(new ErrorResponseDto("Request cannot be null"));
        }

        try
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest(new ErrorResponseDto("Email is required"));
            }

            await authService.ResendConfirmationEmailAsync(request.Email).ConfigureAwait(true);

            // Always return success for security - don't reveal if email exists
            return Ok(new SuccessResponseDto("If your email is registered and not confirmed, you will receive a confirmation email shortly."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while resending confirmation email for {Email}", request.Email);
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponseDto("An error occurred while processing your request"));
        }
    }

    [HttpPost("two-factor/enable")]
    [Authorize]
    public async Task<ActionResult<SetupTwoFactorResponseDto>> EnableTwoFactorAsync()
    {
        try
        {
            var userId = GetLoginUserId();

            var (success, sharedKey, recoveryCodesString, message) = await authService.SetupTwoFactorAsync(userId).ConfigureAwait(true);

            if (!success)
            {
                return BadRequest(new ErrorResponseDto(message));
            }

            return Ok(new SetupTwoFactorResponseDto
            {
                SharedKey = sharedKey,
                RecoveryCodes = recoveryCodesString.Split(';'),
                Message = message,
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while enabling two-factor authentication for user {UserId}", GetLoginUserId());
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponseDto("An error occurred while processing your request"));
        }
    }

    [HttpPost("two-factor/verify")]
    [Authorize]
    public async Task<ActionResult<SuccessResponseDto>> VerifyTwoFactorAsync([FromBody] VerifyTwoFactorRequestDto request)
    {
        if (request == null)
        {
            return BadRequest(new ErrorResponseDto("Request cannot be null"));
        }

        try
        {
            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return BadRequest(new ErrorResponseDto("Verification code is required"));
            }

            var userId = GetLoginUserId();

            var (success, message) = await authService.VerifyTwoFactorAsync(userId, request.Code).ConfigureAwait(true);

            return success
                ? Ok(new SuccessResponseDto(message))
                : BadRequest(new ErrorResponseDto(message));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while verifying two-factor authentication for user {UserId}", GetLoginUserId());
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponseDto("An error occurred while processing your request"));
        }
    }

    [HttpDelete("two-factor")]
    [Authorize]
    public async Task<ActionResult<SuccessResponseDto>> DisableTwoFactor([FromBody] DisableTwoFactorRequestDto request)
    {
        if (request == null)
        {
            return BadRequest(new ErrorResponseDto("Request cannot be null"));
        }

        try
        {
            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new ErrorResponseDto("Password is required"));
            }

            var userId = GetLoginUserId();

            var (success, message) = await authService.DisableTwoFactorAsync(userId, request.Password).ConfigureAwait(true);

            return success
                ? Ok(new SuccessResponseDto(message))
                : BadRequest(new ErrorResponseDto(message));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while disabling two-factor authentication for user {UserId}", GetLoginUserId());
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponseDto("An error occurred while processing your request"));
        }
    }
}
