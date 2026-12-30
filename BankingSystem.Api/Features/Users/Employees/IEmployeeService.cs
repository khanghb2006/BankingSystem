using BankingSystem.Api.Features.Users.Dtos;

namespace BankingSystem.Api.Features.Users.Employees;

// Employee profile use cases
public interface IEmployeeService
{
    Task<EmployeeResponseDto> CreateProfileAsync (
        CreateEmployeeRequestDto request,
        CancellationToken cancellationToken
    );


    Task<EmployeeResponseDto> GetProfileAsync (
        long accountId,
        CancellationToken cancellationToken
    );


    Task<EmployeeResponseDto> UpdateProfileAsync (
        long accountId,
        UpdateEmployeeRequestDto request,
        CancellationToken cancellationToken
    );


    Task<EmployeeResponseDto> UpdatePositionAsync (
        long accountId,
        UpdateEmployeePositionRequestDto request,
        CancellationToken cancellationToken
    );


    Task<EmployeeResponseDto> UpdateStatusAsync (
        long accountId, 
        UpdateEmployeeStatusRequestDto request,
        CancellationToken cancellationToken
    );


    Task<EmployeeResponseDto> AssignBranchAsync (
        long accountId, 
        AssignBranchRequestDto request,
        CancellationToken cancellationToken
    );


    Task<List<EmployeeSummaryResponseDto>> SearchAsync (
        string? citizenId,
        string? fullName,
        CancellationToken cancellationToken
    );
}
