namespace BankingSystem.Api.Features.Users.Dtos;

public record CustomerSummaryResponseDto (
    string CustomerId,
    string FullName,
    string MaskedEmail,
    string MaskedPhoneNumber,
    string BranchId,
    DateTime CreatedAt,
    string Status
);