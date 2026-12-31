using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Accounts.Dtos;

public record CreateBankingAccountRequestDto (
    [Required , RegularExpression(@"^(Savings|Checking|Business)\z")] string AccountType,
    [Required , RegularExpression(@"^(USD|EUR|GBP|JPY|VND)\z")] string Currency
);