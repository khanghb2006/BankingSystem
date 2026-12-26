using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Users.Dtos;

namespace BankingSystem.Api.Features.Users;

// Business rules that the database cannot express with attribute
public class UserService : IUserService
{
    private readonly UserRepository m_repository;

    public UserService(UserRepository repository)
    {
        this.m_repository = repository;
    }


    public async Task<CustomerResponseDto> CreateProfileAsync (
        long accountId,
        CreateCustomerRequestDto request,
        CancellationToken cancellationToken
    )
    {
        // Compared with the server date : a birth date in the future can never be true
        if (request.Dob!.Value > DateOnly.FromDateTime(DateTime.Today))
            throw new ApiException(StatusCodes.Status400BadRequest , 
                "validation" , "Date of birth cannot be in the future");

        return await m_repository.CreateProfileAsync(accountId , request , cancellationToken);
    }


    public async Task<CustomerResponseDto> GetProfileAsync (
        long accountId,
        CancellationToken cancellationToken
    )
    {
        // The proc returns no row (instead of an error) before profile is created
        return await m_repository.GetProfileAsync (accountId, cancellationToken)
            ?? throw new ApiException(
                StatusCodes.Status404NotFound ,
                "customer" , "Customer profile does not exist"
            );
    }


    public async Task<CustomerResponseDto> UpdateProfileAsync (
        long accountId,
        UpdateCustomerRequestDto request,
        CancellationToken cancellationToken
    )
    {
        // Same rule as creation but the date is optional here
        if (request.Dob is not null && 
            request.Dob.Value > DateOnly.FromDateTime(DateTime.Today))
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "validation",
                    "Date of birth cannot be in the future"
                );

        return await m_repository.UpdateProfileAsync(
            accountId , request , cancellationToken
        );
    }


    public async Task<List<CustomerSummaryResponseDto>> SearchAsync (
        string? citizenId,
        string? fullName,
        CancellationToken cancellationToken
    )
    {
        // Blank text means "not provided" : the proc only checks NULL
        citizenId = string.IsNullOrWhiteSpace(citizenId)
            ? null : citizenId.Trim();

        fullName = string.IsNullOrWhiteSpace(fullName)
            ? null : fullName.Trim();

        if (citizenId is null && fullName is null)
            throw new ApiException (
                StatusCodes.Status400BadRequest,
                "validation",
                "Provide citizendId or fullName"
            );

        return await m_repository.SearchAsync(citizenId , fullName, cancellationToken);
    }


    public async Task<CustomerOverviewResponseDto> GetOverviewAsync (
        string customerId,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.GetOveviewAsync (
            customerId , cancellationToken
        );
    }


    public async Task<EmployeeResponseDto> CreateEmployeeProfileAsync (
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

        return await m_repository.CreateEmployeeProfileAsync (
            request, cancellationToken
        );
    }


    public async Task<EmployeeResponseDto>GetEmployeeProfileAsync (
        long accountId,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.GetEmployeeProfileAsync (accountId , cancellationToken)
        ?? throw new ApiException (
            StatusCodes.Status404NotFound , "employee" , "Employee profile does not exitst"
        );
    }


    public async Task<EmployeeResponseDto> UpdateEmployeeProfileAsync (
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

        return await m_repository.UpdateEmployeeProfileAsync (
            accountId , request , cancellationToken
        );

    }
}