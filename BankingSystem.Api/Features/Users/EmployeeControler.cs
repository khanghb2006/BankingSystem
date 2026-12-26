using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Users.Dtos;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace BankingSystem.Api.Features.Users;

// Employee profile endpoints. Management operations are Admin only

[ApiController]
[Route("api/employees")]
public class EmployeeController : ControllerBase
{
    private readonly IUserService m_userService;

    public EmployeeController (IUserService userService)
    {
        this.m_userService = userService;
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
}