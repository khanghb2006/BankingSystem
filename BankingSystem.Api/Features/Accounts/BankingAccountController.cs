using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Accounts.Dtos;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;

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


    // GET api/banking-accounts?number=&customerId=&
    [Authorize(Roles = "Customer,Employee,Admin")]
    [HttpGet]
    public async Task<ApiResponse<List<BankingAccountSummaryResponseDto>>> Search (
        [FromQuery , RegularExpression(@"^[0-9]{1,20}\z")] string? number,
        [FromQuery , MaxLength(10)] string? customerId,
        [FromQuery , RegularExpression(@"^(Savings|Checking|Business)\z")] string? type,
        [FromQuery , RegularExpression(@"^(Active|Frozen|Closed)\z")] string? status,
        [FromQuery] int page = 0,
        [FromQuery] int size = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default
    )
    {
        var bankingAccounts = await m_bankingAccountService.SearchAsync (
            m_currentUser.AccountId, m_currentUser.Role, number ,
            customerId , type , status , cancellationToken
        );

        Response.Headers["X-Total-Count"] = bankingAccounts.Count.ToString();

        return ApiResponse<List<BankingAccountSummaryResponseDto>>.Ok (
            Pagination.Slice(bankingAccounts , page , size)
        );
    }


    // PUT api/banking-accounts/{id}/status
    [Authorize (Roles = "Employee,Admin")]
    [HttpPut("{id:long}/status")]
    public async Task<ApiResponse<BankingAccountResponseDto>> UpdateStatus (
        long id,
        UpdateBankingAccountStatusRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var bankingAccount = await m_bankingAccountService.UpdateStatusAsync (
            id , request.Status , cancellationToken
        );

        return ApiResponse<BankingAccountResponseDto>.Ok (
            bankingAccount , "Banking account status updated"
        );
    }
}