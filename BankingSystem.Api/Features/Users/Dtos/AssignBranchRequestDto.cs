using System.ComponentModel.DataAnnotations;

using BankingSystem.Api.Features.Users.Dtos;

public record AssignBranchRequestDto (
    [Required , MaxLength(10)] string BranchId
);