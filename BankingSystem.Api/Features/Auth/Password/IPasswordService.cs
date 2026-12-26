using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth.Password;

public interface IPasswordService
{
    Task<PasswordUpdatedResponseDto> ChangePasswordAsync (
        long accountId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken
    );


    // Public: ownership is proven by the verified OTP code, not by a token
    Task<PasswordUpdatedResponseDto> ResetPasswordAsync (
        ResetPasswordRequestDto request,
        CancellationToken cancellationToken
    );
}
