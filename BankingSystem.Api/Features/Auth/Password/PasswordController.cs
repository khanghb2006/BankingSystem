using BankingSystem.Api.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth.Password;

// Password endpoints. Change takes the account from the token, reset is public and proven by an OTP code
[ApiController]
[Route("api/auth")]
public class PasswordController : ControllerBase
{
    private readonly IPasswordService m_passwordService;
    private readonly ICurrentUser m_currentUser;

    public PasswordController(IPasswordService passwordService, ICurrentUser currentUser)
    {
        this.m_passwordService = passwordService;
        this.m_currentUser = currentUser;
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
        var result = await m_passwordService.ChangePasswordAsync(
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
        var result = await m_passwordService.ResetPasswordAsync(request , cancellationToken);

        return ApiResponse<PasswordUpdatedResponseDto>.Ok(
            result,
            "Password reset successfully"
        );
    }
}
