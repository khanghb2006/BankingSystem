using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Users.Dtos;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace BankingSystem.Api.Features.Users;

// Employee profile endpoints. Management operations are Admin only,
//      the /me endpoints belong to the signed in Employee

[ApiController]
[Route("api/employees")]
public class EmployeeController : ControllerBase
{
    private readonly IUserService m_userService;
    private readonly ICurrentUser m_currentUser;

    public EmployeeController (IUserService userService , ICurrentUser currentUser)
    {
        this.m_userService = userService;
        this.m_currentUser = currentUser;
    }


    // POST api/employees
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ApiResponse<EmployeeResponseDto>> CreateProfile (
        CreateEmployeeRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var profile = await m_userService.CreateEmployeeProfileAsync (
            request, cancellationToken
        );

        return ApiResponse<EmployeeResponseDto>.Ok(
            profile , "Employee profile created"
        );
    }


    // GET api/employees/me : the profile of whoever owns the token, never someone else's
    [Authorize(Roles = "Employee")]
    [HttpGet("me")]
    public async Task<ApiResponse<EmployeeResponseDto>> GetMyProfile (
        CancellationToken cancellationToken
    )
    {
        var profile = await m_userService.GetEmployeeProfileAsync(
            m_currentUser.AccountId , cancellationToken
        );

        return ApiResponse<EmployeeResponseDto>.Ok(profile);
    }


    // PUT api/employees/me : partial update of the token owner's own profile
    [Authorize(Roles = "Employee")]
    [HttpPut("me")]
    public async Task<ApiResponse<EmployeeResponseDto>> UpdateMyProfile (
        [FromBody] UpdateEmployeeRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var profile = await m_userService.UpdateEmployeeProfileAsync(
            m_currentUser.AccountId , request , cancellationToken
        );

        return ApiResponse<EmployeeResponseDto>.Ok(profile);
    }
}