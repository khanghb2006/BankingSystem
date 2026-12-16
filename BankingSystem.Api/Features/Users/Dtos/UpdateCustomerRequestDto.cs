using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Users.Dtos;

/* 
    Body of PUT /api/customer/me. Every field is optional only the sent ones change
    
    Citize id, branch and ids are deliberately absent so a customer can never edit them
*/

public record UpdateCustomerRequestDto (
    [MinLength(1) , MaxLength(100)] string? Fullname,
    DateOnly? Dob,
    [RegularExpression(@"^(Male|Female|Other)\z")] string? Gender,
    [MinLength(1) , MaxLength(255)] string? Address
);