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
}