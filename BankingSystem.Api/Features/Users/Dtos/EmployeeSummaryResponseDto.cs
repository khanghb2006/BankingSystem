namespace BankingSystem.Api.Features.Users.Dtos;

public record EmployeeSummaryResponseDto (
    string EmployeeId,
    string FullName,
    string Position,
    string BranchId,
    string MaskedEmail,
    string MaskedPhone,
    string MaskedCitizenId,
    DateTime HiredAt,
    string Status
);