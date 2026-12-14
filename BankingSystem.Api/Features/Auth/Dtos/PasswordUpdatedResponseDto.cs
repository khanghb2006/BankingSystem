namespace BankingSystem.Api.Features.Auth.Dtos;

// Confirms a password write; deliberately carries nothing about the password
public record PasswordUpdatedResponseDto (
    long AccountId,
    DateTime UpdatedAt
);