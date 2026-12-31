using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Accounts.Dtos;

public record UpdateBankingAccountStatusRequestDto (
    [Required , RegularExpression(@"^(Active|Frozen|Closed)\z")] string Status
);