namespace BankingSystem.Api.Features.Accounts.Dtos;

public record BankingAccountResponseDto (
    long BankAccountId,
    string BankAccountNumber,
    string CustomerId,
    string FullName,
    string AccountType,
    string Currency,
    decimal Balance,
    decimal AvailableBalance,
    string BranchId,
    string BranchName,
    DateTime OpenedAt,
    DateTime? ClosedAt,
    string Status
);