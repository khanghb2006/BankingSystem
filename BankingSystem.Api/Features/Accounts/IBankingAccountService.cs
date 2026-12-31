using BankingSystem.Api.Features.Accounts.Dtos;

namespace BankingSystem.Api.Features.Accounts;

public interface IBankingAccountService
{
    Task<BankingAccountResponseDto> CreateAsync (
        long accountId,
        CreateBankingAccountRequestDto request,
        CancellationToken cancellationToken
    );


    Task<BankingAccountResponseDto> GetByIdAsync (
        long accountId,
        string role,
        long bankAccountId,
        CancellationToken cancellationToken
    );


    // Throws 403 when the banking account belongs to someone else
    Task EnsureOwnedAsync (
        long accountId,
        long bankAccountId,
        CancellationToken cancellationToken
    );


    Task<List<BankingAccountSummaryResponseDto>> SearchAsync (
        long accountId,
        string role,
        string? bankAccountNumber,
        string? customerId,
        string? accountType,
        string? status,
        CancellationToken cancellationToken
    );


    Task<BankingAccountResponseDto> UpdateStatusAsync (
        long bankAccountId,
        string status,
        CancellationToken cancellationToken
    );
}