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
}