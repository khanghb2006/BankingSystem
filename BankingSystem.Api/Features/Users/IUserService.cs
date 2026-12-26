using BankingSystem.Api.Features.Users.Dtos;

namespace BankingSystem.Api.Features.Users;

/*
    Customer profile use cases. Other features depend on this interface
*/
public interface IUserService
{
    Task<CustomerResponseDto> CreateProfileAsync (
        long accountId,
        CreateCustomerRequestDto request,
        CancellationToken cancellationToken
    );

    Task<CustomerResponseDto> GetProfileAsync (
        long accountId,
        CancellationToken cancellationToken
    );


    Task<CustomerResponseDto> UpdateProfileAsync (
        long accountId,
        UpdateCustomerRequestDto request,
        CancellationToken cancellationToken
    );


    Task<List<CustomerSummaryResponseDto>> SearchAsync (
        string? citizenId,
        string? fullName,
        CancellationToken cancellationToken
    );

    Task<CustomerOverviewResponseDto> GetOverviewAsync (
        string customerId,
        CancellationToken cancellationToken
    );


    Task<EmployeeResponseDto> CreateEmployeeProfileAsync (
        CreateEmployeeRequestDto request,
        CancellationToken cancellationToken
    );


    Task<EmployeeResponseDto> GetEmployeeProfileAsync (
        long accountId,
        CancellationToken cancellationToken
    );


    Task<EmployeeResponseDto> UpdateEmployeeProfileAsync (
        long accountId,
        UpdateEmployeeRequestDto reuest,
        CancellationToken cancellationToken
    );
}