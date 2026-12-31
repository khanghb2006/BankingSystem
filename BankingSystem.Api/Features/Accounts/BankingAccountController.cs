using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Accounts.Dtos;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace BankingSystem.Api.Features.Accounts;

[ApiController]
[Route("api/banking-accounts")]
public class BankingAccountController : ControllerBase
{
    private readonly IBankingAccountService m_bankingAccountService;
    private readonly ICurrentUser m_currentUser;

    public BankingAccountController (
        IBankingAccountService bankingAccountService,
        ICurrentUser currentUser
    )
    {
        this.m_bankingAccountService = bankingAccountService;
        this.m_currentUser = currentUser;
    }

    
    // POST api/banking-accounts : a customer opens an account for themselve
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<ApiResponse<BankingAccountResponseDto>> Create(
        CreateBankingAccountRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var bankingAccount = await m_bankingAccountService.CreateAsync (
            m_currentUser.AccountId , request , cancellationToken
        );

        Response.StatusCode = StatusCodes.Status201Created;

        return ApiResponse<BankingAccountResponseDto>.Ok (
            bankingAccount , "Banking account opened"
        );
    }


    // GET api/banking-account/{id}
    [Authorize (Roles = "Customer,Employee")]
    [HttpGet("{id:long}")]
    public async Task<ApiResponse<BankingAccountResponseDto>> GetById (
        long id,
        CancellationToken cancellationToken
    )
    {   
        var bankingAccount = await m_bankingAccountService.GetByIdAsync (
            m_currentUser.AccountId,
            m_currentUser.Role,
            id,
            cancellationToken
        );

        return ApiResponse<BankingAccountResponseDto>.Ok (
            bankingAccount
        );
    }

}