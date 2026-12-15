using System.Data;
using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Users.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.Api.Features.Users;

/*
    Customer profile endpoints. The account always comes from the
        token, never from the body so the customer can only act on their profile
*/

[ApiController]
[Route("/api/customers")]
public class UserController : ControllerBase
{
    private readonly IUserService m_userService;
    private readonly ICurrentUser m_currentUser;

    public UserController(IUserService userService , ICurrentUser currentUser)
    {
        this.m_userService = userService;   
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
        var profile = await m_userService.CreateProfileAsync (
            m_currentUser.AccountId,
            request,
            cancellationToken
        );

        return ApiResponse<CustomerResponseDto>.Ok(
            profile, "Customer profile created"
        );
    }
}