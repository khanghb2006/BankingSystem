namespace BankingSystem.Api.Features.Accounts.Dtos;

public record BankingAccountSummaryResponseDto (
    long BankAccountId,
    string BankAccountNumber,
    string CustomerId,
    string FullName,
    string AccountType,
    string Status
);