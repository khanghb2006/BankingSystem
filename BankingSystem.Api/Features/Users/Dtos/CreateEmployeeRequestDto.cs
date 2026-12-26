using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Users.Dtos;

/*
    Body of POST /api/employees (Admin only)
*/
public record CreateEmployeeRequestDto (
    [Range(1 , long.MaxValue)] long AccountId,
    [Required , MaxLength(10)] string BranchId,
    [Required , MaxLength(100)] string FullName,
    [Required] DateOnly? Dob,
    [Required , RegularExpression(@"^(Male|Female|Other)\z")] string Gender,
    [Required , RegularExpression(@"^[0-9]{9,20}\z")] string CitizenId,
    [Required , MaxLength(255)] string Address,
    [Required , RegularExpression(@"^(Manager|Teller|Loan Officer|Customer Service)\z")] string Position
);