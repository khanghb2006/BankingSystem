using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Users.Dtos;

/*
    Body of PUT api/employees/me. Every field is optional, only the sent ones change

    Branch, position, status and citizen id are deliberately absent
*/

public record UpdateEmployeeRequestDto (
    [MinLength(1) , MaxLength(100)] string? FullName,
    DateOnly? Dob,
    [RegularExpression(@"^(Male|Female|Other)\z")] string? Gender,
    [MinLength(1) , MaxLength(255)] string? Address
);