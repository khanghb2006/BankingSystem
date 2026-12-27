using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Auth.Registration;
using BankingSystem.Api.Features.Auth.Dtos;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Data;

namespace BankingSystem.Api.Features.Users.Admin;

/*
    Operations only an Admin may perform. The role is checked by the 
        token, never by anything the client sends in the body
*/  
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    
    private readonly IRegistrationService m_registrationService;

    public AdminController (IRegistrationService registrationService)
    {
        this.m_registrationService = registrationService;
    }


    /* 
        POST api/admin/employees-account
            + step 1 : login account only
            + step 2 : (POST api/employees) : attaches the employee profile
    */
    [HttpPost("employee-accounts")]
    public async Task<ApiResponse<AccountResponseDto>> CreateEmployeeAccount (
        RegisterRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var account = await m_registrationService.CreateEmployeeAccountAsync (
            request , cancellationToken  
        );

        return ApiResponse<AccountResponseDto>.Ok(
            account,
            "Employee account created. Next step : create the employee profile"
        );
    }
}