namespace BankingSystem.Api.Features.Users.Dtos;

// Mirrors vw_CustomerDetails: email, phone and citizen id arrive already masked by the database.
public record CustomerResponseDto(
    string CustomerId,
    long AccountId,
    string Username,
    string MaskedEmail,
    string MaskedPhoneNumber,
    string FullName,
    DateOnly Dob,
    string Gender,
    string MaskedCitizenId,
    string Address,
    string BranchId,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);