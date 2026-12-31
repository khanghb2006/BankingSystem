using BankingSystem.Api.Features.Accounts.Dtos;

namespace BankingSystem.Api.Features.Accounts;

public interface IBankingAccountService
{
    Task<BankingAccountResponseDto> CreateAsync (
        long accountId,
        CreateBankingAccountRequestDto request,
        CancellationToken cancellationToken
    );
}