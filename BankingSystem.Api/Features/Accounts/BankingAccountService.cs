using BankingSystem.Api.Features.Accounts.Dtos;
using BankingSystem.Api.Features.Users.Customers;

namespace BankingSystem.Api.Features.Accounts;

public class BankingAccountService : IBankingAccountService
{
    private readonly BankingAccountRepository m_repository;
    private readonly ICustomerService m_customerService;

    public BankingAccountService (
        BankingAccountRepository repository,
        ICustomerService customerService
    )
    {
        this.m_customerService = customerService;
        this.m_repository = repository;
    }


    public async Task<BankingAccountResponseDto> CreateAsync (
        long accountId,
        CreateBankingAccountRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var customer = await m_customerService.GetProfileAsync (
            accountId , cancellationToken
        );

        return await m_repository.CreateAsync (
            customer.CustomerId, request , cancellationToken
        );
    }

}