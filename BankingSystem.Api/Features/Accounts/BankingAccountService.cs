using BankingSystem.Api.Common;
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


    public async Task<BankingAccountResponseDto> GetByIdAsync (
        long accountId,
        string role,
        long bankAccountId,
        CancellationToken cancellationToken
    )
    {
        var bankingAccount = await m_repository.GetByIdAsync (
            bankAccountId , cancellationToken
        );

        if (role == "Customer")
            await EnsureOwnedAsync (accountId , bankingAccount , cancellationToken);

        return bankingAccount;
    }


    public async Task EnsureOwnedAsync (
        long accountId,
        long bankAccountId,
        CancellationToken cancellationToken
    )
    {
        var bankingAccount = await m_repository.GetByIdAsync (
            bankAccountId , cancellationToken
        );

        await EnsureOwnedAsync (accountId , bankingAccount , cancellationToken);
    }


    // Shared so reading the details does not load the banking account twice
    private async Task EnsureOwnedAsync (
        long accountId,
        BankingAccountResponseDto bankingAccount,
        CancellationToken cancellationToken
    )
    {
        var customer = await m_customerService.GetProfileAsync (
            accountId , cancellationToken
        );

        if (customer.CustomerId != bankingAccount.CustomerId)
            throw new ApiException (StatusCodes.Status403Forbidden , "auth" , "This banking account is not yours");

    }


    public async Task<List<BankingAccountSummaryResponseDto>> SearchAsync (
        long accountId,
        string role,
        string? bankAccountNumber,
        string? customerId,
        string? accountType,
        string? status,
        CancellationToken cancellationToken
    )
    {
        if (role == "Customer")
        {
            var customer = await m_customerService.GetProfileAsync (
                accountId , cancellationToken
            );

            customerId = customer.CustomerId;
        }
        else if (bankAccountNumber is null && customerId is null)
            throw new ApiException (StatusCodes.Status400BadRequest , 
                    "validation" , "Provide number or customerId");

        return await m_repository.SearchAsync (
            bankAccountNumber , customerId , accountType , status , cancellationToken
        );
    }


    public async Task<BankingAccountResponseDto> UpdateStatusAsync (
        long bankAccountId,
        string status,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.UpdateStatusAsync (
            bankAccountId , status , cancellationToken
        );
    }
}