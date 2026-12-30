using System.ComponentModel.DataAnnotations;
using System.Data;
using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Users.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.Api.Features.Users.Customers;

/*
    Customer profile endpoints. The account always comes from the
        token, never from the body so the customer can only act on their profile
*/

[ApiController]
[Route("/api/customers")]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService m_customerService;
    private readonly ICurrentUser m_currentUser;

    public CustomerController(ICustomerService customerService , ICurrentUser currentUser)
    {
        this.m_customerService = customerService;   
        this.m_currentUser = currentUser;
    }


    // POST api/customers : one profile per actvated customer account
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<ApiResponse<CustomerResponseDto>> CreateProfile (
        CreateCustomerRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var profile = await m_customerService.CreateProfileAsync (
            m_currentUser.AccountId,
            request,
            cancellationToken
        );

        return ApiResponse<CustomerResponseDto>.Ok(
            profile, "Customer profile created"
        );
    }


    // GET api/customers/me : the profile of whoever owns the token, never someone else's 
    [Authorize(Roles = "Customer")]
    [HttpGet("me")]
    public async Task<ApiResponse<CustomerResponseDto>> GetMyProfile (
        CancellationToken cancellationToken
    )
    {
        var profile = await m_customerService.GetProfileAsync(
            m_currentUser.AccountId , cancellationToken
        );

        return ApiResponse<CustomerResponseDto>.Ok(profile);
    }


    // PUT api/customers/me : partial update of the token owner's own profile
    [Authorize(Roles = "Customer")]
    [HttpPut("me")]
    public async Task<ApiResponse<CustomerResponseDto>> UpdateMyProfile (
        [FromBody] UpdateCustomerRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var profile = await m_customerService
            .UpdateProfileAsync(m_currentUser.AccountId , request , cancellationToken);


        return ApiResponse<CustomerResponseDto>.Ok(profile);
    }


    // GET api/customer?citizendId=&fullName=&page=&size=&
    [Authorize(Roles = "Employee , Admin")]
    [HttpGet]
    public async Task<ApiResponse<List<CustomerSummaryResponseDto>>> Search (
        [FromQuery , MaxLength(20)] string? citizenId,
        [FromQuery] string? fullName,
        [FromQuery] int page = 0,
        [FromQuery] int size = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default
    )
    {
        var customers = await m_customerService.SearchAsync (
            citizenId, fullName, cancellationToken
        );

        // The total counts every match not only the current page
        Response.Headers["X-Total-Count"] = customers.Count.ToString();

        return ApiResponse<List<CustomerSummaryResponseDto>>.Ok (
            Pagination.Slice(customers , page , size)
        );
    }


    //GET api/customers/ {customerId}/summary
    [Authorize(Roles = "Employee,Admin")]
    [HttpGet("{customerId}/summary")]
    public async Task<ApiResponse<CustomerOverviewResponseDto>> GetOverview (
        [MaxLength(10)] string customerId,
        CancellationToken cancellationToken
    )
    {
        var overview = await m_customerService.GetOverviewAsync (
            customerId , cancellationToken
        );

        return ApiResponse<CustomerOverviewResponseDto>.Ok(overview);
    }


    // PUT api/customers/{customerId}/branch
    [Authorize(Roles = "Employee")]
    [HttpPut("{customerId}/branch")]
    public async Task<ApiResponse<CustomerResponseDto>> AssignBranch (
        [MaxLength(10)] string customerId,
        [FromBody] AssignBranchRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var profile = await m_customerService.AssignBranchAsync (
            m_currentUser.AccountId , customerId , request , cancellationToken
        );

        return ApiResponse<CustomerResponseDto>.Ok (
            profile , "Customer branch assigned"
        );
    }
}