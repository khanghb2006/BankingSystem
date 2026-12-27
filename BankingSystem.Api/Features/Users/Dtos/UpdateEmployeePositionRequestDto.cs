using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Users.Dtos;

public record UpdateEmployeePositionRequestDto (
    [Required , MaxLength(50)] string Position
);