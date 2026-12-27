using BankingSystem.Api.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth.Registration;

// Public registration, OTP and activation endpoints. Every secret (password , OTP code) travels in POST body
[ApiController]
[Route("api/auth")]
public class RegistrationController : ControllerBase
{
    private readonly IRegistrationService m_registrationService;

    public RegistrationController(IRegistrationService registrationService)
    {
        this.m_registrationService = registrationService;
    }


    // POST /api/auth/register
    [HttpPost("register")]
    public async Task<ApiResponse<AccountResponseDto>> Register (
        RegisterRequestDto request,
        CancellationToken cancellation
    )
    {
        var account = await m_registrationService.RegisterAsync(request , cancellation);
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
        var otp = await m_registrationService.RequestOtpAsync(request , cancellation);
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
        var account = await m_registrationService.VerifyOtpAsync(request , cancellation);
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
        var account = await m_registrationService.ActivateAsync(request , cancellation);
        return ApiResponse<AccountResponseDto>.Ok(
            account,
            "Account activated. You can now log in"
        );
    }
}
