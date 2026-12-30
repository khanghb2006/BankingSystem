using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Branches.Dtos;

public record CreateBranchRequestDto (
    [Required , MaxLength(100)] string BranchName,
    [Required , MaxLength(100)] string Address,
    [Required , RegularExpression(@"^[0-9]{9,20}\z")] string PhoneNumber
);