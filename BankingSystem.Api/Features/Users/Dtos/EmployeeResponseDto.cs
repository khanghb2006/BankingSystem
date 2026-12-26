namespace BankingSystem.Api.Features.Users.Dtos;

public record EmployeeResponseDto (
    string EmployeeId,
    long AccountId,
    string Username,
    string MaskedEmail,
    string MaskedPhone,
    string MaskedCitizenId,
    string FullName,
    string Gender,
    DateOnly Dob,
    string BranchId,
    string Position,
    DateTime HiredAt,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);