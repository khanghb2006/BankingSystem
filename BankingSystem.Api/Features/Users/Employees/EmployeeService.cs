using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Users.Dtos;

namespace BankingSystem.Api.Features.Users.Employees;

// Business rules that the database cannot express with attribute
public class EmployeeService : IEmployeeService
{
    private readonly EmployeeRepository m_repository;

    public EmployeeService(EmployeeRepository repository)
    {
        this.m_repository = repository;
    }


    public async Task<EmployeeResponseDto> CreateProfileAsync (
        CreateEmployeeRequestDto request,
        CancellationToken cancellationToken
    )
    {
        if (request.Dob!.Value > DateOnly.FromDateTime(DateTime.Today))
            throw new ApiException (
                StatusCodes.Status400BadRequest,
                "validation",
                "Date of birth cannot be in the future"
            );

        return await m_repository.CreateProfileAsync (
            request, cancellationToken
        );
    }


    public async Task<EmployeeResponseDto>GetProfileAsync (
        long accountId,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.GetProfileAsync (accountId , cancellationToken)
        ?? throw new ApiException (
            StatusCodes.Status404NotFound , "employee" , "Employee profile does not exist"
        );
    }


    public async Task<EmployeeResponseDto> UpdateProfileAsync (
        long accountId,
        UpdateEmployeeRequestDto request,
        CancellationToken cancellationToken
    )
    {
        if (request.Dob is not null && request.Dob.Value > 
            DateOnly.FromDateTime(DateTime.Today))
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "validation" , "Date of birth cannot be in the future"
                );

        return await m_repository.UpdateProfileAsync (
            accountId , request , cancellationToken
        );

    }


    public async Task<EmployeeResponseDto> UpdatePositionAsync (
        long accountId,
        UpdateEmployeePositionRequestDto request,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.UpdatePositionAsync (
            accountId , request , cancellationToken
        );
    }


    public async Task<EmployeeResponseDto> UpdateStatusAsync (
        long accountId,
        UpdateEmployeeStatusRequestDto request,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.UpdateStatusAsync (
            accountId , request , cancellationToken
        );
    }


    public async Task<EmployeeResponseDto> AssignBranchAsync (
        long accountId,
        AssignBranchRequestDto request,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.AssignBranchAsync (
            accountId , request , cancellationToken
        );
    }


    public async Task<List<EmployeeSummaryResponseDto>> SearchAsync (
        string? citizenId,
        string? fullName,
        CancellationToken cancellationToken
    )
    {
        citizenId = string.IsNullOrWhiteSpace(citizenId)
            ? null : citizenId.Trim();

        fullName = string.IsNullOrWhiteSpace(fullName)
            ? null : fullName.Trim();

        if (citizenId is null && fullName is null) 
            throw new ApiException (
                StatusCodes.Status400BadRequest ,
                "validation",
                "Please provide citizenId or fullName"
            );

        return await m_repository.SearchAsync (
            citizenId , fullName , cancellationToken
        );
    }
}
