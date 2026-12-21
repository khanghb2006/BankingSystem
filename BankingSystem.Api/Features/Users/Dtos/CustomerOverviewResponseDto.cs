namespace BankingSystem.Api.Features.Users.Dtos;

public record CustomerOverviewResponseDto (
    string CustomerId,
    string FullName,
    string MaskedEmail,
    string MaskedPhoneNumber,
    int NumberOfBankingAccounts,
    int NumberOfCards
);