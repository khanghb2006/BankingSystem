using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Users.Dtos;

public record UpdateEmployeeStatusRequestDto (
    [Required , MaxLength(20)] string Status
);