using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Users.Dtos;

/*
    Body of POST /api/customers. There is deliberately no account id :
        the profile always belongs to the callers, whose account comes from the token

    Limits mirror the Customer table so oversized input is rejected before reaching the db
*/

public record CreateCustomerRequestDto(
    [Required , MaxLength(100)] string FullName,
    [Required] DateOnly? Dob,
    [Required, RegularExpression(@"^(Male|Female|Other)\z")] string Gender,
    [Required, RegularExpression(@"^[0-9]{9,20}\z")] string CitizenId,
    [Required , MaxLength(255)] string Address,
    [Required , MaxLength(10)] string BranchId
);