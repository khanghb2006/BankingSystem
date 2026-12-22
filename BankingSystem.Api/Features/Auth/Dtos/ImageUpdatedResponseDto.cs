namespace BankingSystem.Api.Features.Auth.Dtos;

public record ImageUpdatedResponseDto (
    long AccountId,
    string ImageUrl,
    DateTime UpdatedAt
);