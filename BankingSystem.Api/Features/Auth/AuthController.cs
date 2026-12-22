using BankingSystem.Api.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth;

/*
    Public registration and activate endpoints. Map the route, call the service and
        wrap the result in the standard envelope
    Every secret (password , OTP code) travels in POST body 
*/
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService m_authService;
    private readonly ICurrentUser m_currentUser;

    public AuthController(IAuthService authService , ICurrentUser currentUser)
    {
        this.m_authService = authService;
        this.m_currentUser = currentUser;
    }

    // POST /api/auth/register
    [HttpPost("register")]
    public async Task<ApiResponse<AccountResponseDto>> Register (
        RegisterRequestDto request,
        CancellationToken cancellation
    )
    {
        var account = await m_authService.RegisterAsync(request , cancellation);
        return ApiResponse<AccountResponseDto>.Ok(
            account,
            "Registration successful. Please verify your account via OTP"
        );
    }

    // POST api/auth/otp
    [HttpPost("otp")]
    public async Task<ApiResponse<OtpResponseDto>> RequestOtp (
        RequestOtpDto request,
        CancellationToken cancellation
    )
    {
        var otp = await m_authService.RequestOtpAsync(request , cancellation);
        return ApiResponse<OtpResponseDto>.Ok(
            otp,
            "OTP code generated. Please check your email or phone"
        );
    }

    // POST api/auth/otp/verify
    [HttpPost("otp/verify")]
    public async Task<ApiResponse<AccountResponseDto>> VerifyOtp (
        VerifyOtpRequestDto request,
        CancellationToken cancellation
    )
    {
        var account = await m_authService.VerifyOtpAsync(request , cancellation);
        return ApiResponse<AccountResponseDto>.Ok(
            account,
            "OTP verified. Please activate your account"
        );
    }

    // POST api/auth/activate
    [HttpPost("activate")]
    public async Task<ApiResponse<AccountResponseDto>> Activate (
        ActivateRequestDto request,
        CancellationToken cancellation
    )
    {
        var account = await m_authService.ActivateAsync(request , cancellation);
        return ApiResponse<AccountResponseDto>.Ok(
            account,
            "Account activated. You can now log in"
        );
    }


    // POST api/auth/login
    [HttpPost("login")]
    public async Task<ApiResponse<LoginResponseDto>> Login(
        LoginRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var userAgent = Request.Headers.UserAgent.ToString();

        var device = string.IsNullOrEmpty(userAgent) ? "unknown" : userAgent;

        var result = await m_authService.LoginAsync(request , ipAddress , device , cancellationToken);

        return ApiResponse<LoginResponseDto>.Ok(result , "Login successful");

    }


    // GET api/auth/me : the profile of whoever owns the token, never someone else's
    [Authorize]
    [HttpGet("me")]
    public async Task<ApiResponse<AccountResponseDto>> Me (CancellationToken cancellationToken)
    {
        var account = await m_authService.GetAccountAsync(m_currentUser.AccountId , cancellationToken);
        return ApiResponse<AccountResponseDto>.Ok(account);
    }


    // POST api/auth/password/change: the account always comes from the token
    //      never from the body

    [Authorize]
    [HttpPost("password/change")]
    public async Task<ApiResponse<PasswordUpdatedResponseDto>> ChangePassword (
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var result = await m_authService.ChangePasswordAsync(
            m_currentUser.AccountId,
            request,
            cancellationToken
        );

        return ApiResponse<PasswordUpdatedResponseDto>.Ok (
            result,
            "Password changed successfully"
        );
    }


    // POST api/auth/password/reset : public because the caller has forgotten their password.
    //      The verified OTP code in the body takes the place of the token
    [HttpPost("password/reset")]
    public async Task<ApiResponse<PasswordUpdatedResponseDto>> ResetPassword (
        ResetPasswordRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var result = await m_authService.ResetPasswordAsync(request , cancellationToken);

        return ApiResponse<PasswordUpdatedResponseDto>.Ok(
            result,
            "Password reset successfully"
        );
    }


    // PUT api/auth/me/image
    [Authorize]
    [HttpPut("me/image")]
    public async Task<ApiResponse<ImageUpdatedResponseDto>> ChangeImage (
        ChangeImageRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var result = await m_authService.ChangeImageAsync (
            m_currentUser.AccountId,
            request,
            cancellationToken
        );

        return ApiResponse<ImageUpdatedResponseDto>.Ok(
            result, "Image updated successfully"
        );

    }
}