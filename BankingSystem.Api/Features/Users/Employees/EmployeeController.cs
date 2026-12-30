using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Users.Dtos;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Users.Employees;

// Employee profile endpoints. Management operations are Admin only,
//      the /me endpoints belong to the signed in Employee

[ApiController]
[Route("api/employees")]
public class EmployeeController : ControllerBase
{
    private readonly IEmployeeService m_employeeService;
    private readonly ICurrentUser m_currentUser;

    public EmployeeController (IEmployeeService employeeService , ICurrentUser currentUser)
    {
        this.m_employeeService = employeeService;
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
        var profile = await m_employeeService.CreateProfileAsync (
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
        var profile = await m_employeeService.GetProfileAsync(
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
        var profile = await m_employeeService.UpdateProfileAsync(
            m_currentUser.AccountId , request , cancellationToken
        );

        return ApiResponse<EmployeeResponseDto>.Ok(profile);
    }


    // PUT api/employees/{accountId}/position : Admin changes the position of any employee
    [Authorize(Roles = "Admin")]
    [HttpPut("{accountId:long}/position")]
    public async Task<ApiResponse<EmployeeResponseDto>> UpdatePosition(
        long accountId,
        [FromBody] UpdateEmployeePositionRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var profile = await m_employeeService.UpdatePositionAsync (
            accountId , request , cancellationToken
        );

        return ApiResponse<EmployeeResponseDto>.Ok (
            profile , "Employee position updated"
        );
    }

    // PUT api/employees/{accountId}/status : only Admin can change any employee status
    [Authorize(Roles = "Admin")]
    [HttpPut("{accountId:long}/status")]
    public async Task<ApiResponse<EmployeeResponseDto>> UpdateStatus (
        long accountId,
        [FromBody] UpdateEmployeeStatusRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var profile = await m_employeeService.UpdateStatusAsync (
            accountId, request , cancellationToken
        );

        return ApiResponse<EmployeeResponseDto>.Ok (
            profile , "Employee status updated"
        );
    }


    // PUT api/employees/{accountId}/branch : Admin moves employee to another branch
    [Authorize (Roles = "Admin")]
    [HttpPut("{accountId:long}/branch")]
    public async Task<ApiResponse<EmployeeResponseDto>> AssignBranch (
        long accountId,
        [FromBody] AssignBranchRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var profile = await m_employeeService.AssignBranchAsync (
            accountId , request , cancellationToken
        );

        return ApiResponse<EmployeeResponseDto>.Ok (
            profile , "Employee branch assigned"
        );
    }


    // GET api/employee?citizenId=&fullName=&
    [Authorize (Roles = "Admin")]
    [HttpGet]
    public async Task<ApiResponse<List<EmployeeSummaryResponseDto>>> Search (
        [FromQuery , MaxLength(20)] string? citizenId,
        [FromQuery] string? fullName,
        [FromQuery] int page = 0,
        [FromQuery] int size = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default
    )
    {
        var employees = await m_employeeService.SearchAsync (
            citizenId , fullName , cancellationToken
        );

        Response.Headers["X-Total-Count"] = employees.Count.ToString();

        return ApiResponse<List<EmployeeSummaryResponseDto>>.Ok (
            Pagination.Slice(employees, page , size)
        );
    }
}