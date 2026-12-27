using BankingSystem.Api.Common;
using Microsoft.AspNetCore.Identity;
using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth.Password;

// Change and reset password. Salted hashes can only be checked here, never in the database
public class PasswordService : IPasswordService
{
    private readonly AuthRepository m_repository;

    private readonly PasswordHasher<string> m_passwordHasher = new PasswordHasher<string>();

    public PasswordService(AuthRepository repository)
    {
        this.m_repository = repository;
    }


    public async Task<PasswordUpdatedResponseDto> ChangePasswordAsync (
        long accountId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var account = await m_repository.GetCredentialsByIdAsync(accountId , cancellationToken)
            ?? throw new ApiException(StatusCodes.Status401Unauthorized , "auth" , "Authentication required");

        // Salted hashes can only be checked here

        var verification = m_passwordHasher.VerifyHashedPassword (
            account.Username,
            account.PasswordHash,
            request.OldPassword
        );

        if (verification == PasswordVerificationResult.Failed)
            throw new ApiException(StatusCodes.Status409Conflict , "account" , "Old password is incorrect");

        if (request.NewPassword == request.OldPassword)
            throw new ApiException(StatusCodes.Status409Conflict , "account" , "New password must differ from old password");

        var newPasswordHash = m_passwordHasher.HashPassword(account.Username , request.NewPassword);

        return await m_repository.ChangePasswordAsync(
            accountId,
            account.PasswordHash,
            newPasswordHash,
            cancellationToken
        );
    }


    public async Task<PasswordUpdatedResponseDto> ResetPasswordAsync (
        ResetPasswordRequestDto request,
        CancellationToken cancellationToken
    )
    {
        // The hasher never reads its user argument, so no account lookup is needed here:
        // the proc alone decides whether the account and the code are acceptable
        var newPasswordHash = m_passwordHasher.HashPassword(string.Empty , request.NewPassword);

        return await m_repository.ResetPasswordAsync(
            request.AccountId,
            request.OtpCode,
            newPasswordHash,
            cancellationToken
        );
    }
}
