using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth.Account;

public interface IAccountService
{
    Task<LoginResponseDto> LoginAsync (
        LoginRequestDto request,
        string ipAddress,
        string device,
        CancellationToken cancellationToken
    );


    Task<AccountResponseDto> GetAccountAsync (
        long accountId,
        CancellationToken cancellationToken
    );


    Task<ImageUpdatedResponseDto> ChangeImageAsync (
        long accountId,
        ChangeImageRequestDto request,
        CancellationToken cancellationToken
    );
}
