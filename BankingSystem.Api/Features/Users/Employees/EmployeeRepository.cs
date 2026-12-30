using BankingSystem.Api.Data;
using BankingSystem.Api.Features.Users.Dtos;

namespace BankingSystem.Api.Features.Users.Employees;

// One method per stored procedure. It only maps rows to DTO
public class EmployeeRepository
{
    private readonly StoredProcedureExecutor m_executor;

    public EmployeeRepository(StoredProcedureExecutor executor)
    {
        this.m_executor = executor;
    }


    // dbo.sp_employee_create_profile 
    public async Task<EmployeeResponseDto> CreateProfileAsync (
        CreateEmployeeRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = request.AccountId,
            ["@branch_id"] = request.BranchId,
            ["@full_name"] = request.FullName,
            ["@dob"] = request.Dob!.Value.ToDateTime(TimeOnly.MinValue),
            ["@gender"] = request.Gender,
            ["@citizen_id"] = request.CitizenId,
            ["@address"] = request.Address,
            ["@position"] = request.Position
        };

        var rows = await m_executor.QueryAsync(
            "dbo.sp_employee_create_profile",
            parameters,
            cancellationToken
        );

        return ToEmployee(rows[0]);
    }


    // dbo.sp_employee_get_profile
    public async Task<EmployeeResponseDto?> GetProfileAsync (
        long accountId,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_employee_get_profile",
            parameters,
            cancellationToken
        );

        if (rows.Count == 0) return null;

        return ToEmployee(rows[0]);
    }


    // dbo.sp_employee_update_profile : null parameter mean keep the current value
    public async Task<EmployeeResponseDto>UpdateProfileAsync (
        long accountId,
        UpdateEmployeeRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@full_name"] = request.FullName,
            ["@dob"] = request.Dob?.ToDateTime(TimeOnly.MinValue),
            ["@gender"] = request.Gender,
            ["@address"] = request.Address
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_employee_update_profile",
            parameters,
            cancellationToken
        );

        return ToEmployee(rows[0]);
    }

        // Shared by every employee endpoint
    private static EmployeeResponseDto ToEmployee (ResultRow row)
    {
        return new EmployeeResponseDto (
            EmployeeId: row.Get<string>("employee_id").Trim(),
            AccountId: row.Get<long>("account_id"),
            Username: row.Get<string>("username"),
            MaskedEmail: row.Get<string>("masked_email"),
            MaskedPhone: row.Get<string>("masked_phone"),
            MaskedCitizenId: row.Get<string>("masked_citizen_id"),
            FullName: row.Get<string>("full_name"),
            Gender: row.Get<string>("gender"),
            Dob: DateOnly.FromDateTime(row.Get<DateTime>("dob")),
            BranchId: row.Get<string>("branch_id").Trim(),
            Position: row.Get<string>("position"),
            HiredAt: row.Get<DateTime>("hired_at"),
            Status: row.Get<string>("status"),
            CreatedAt: row.Get<DateTime>("created_at"),
            UpdatedAt: row.Get<DateTime?>("updated_at")
        );
    }


        // Shared by every employee search result
    private static EmployeeSummaryResponseDto ToEmployeeSummary (ResultRow row)
    {
        return new EmployeeSummaryResponseDto (
            EmployeeId: row.Get<string>("employee_id").Trim(),
            FullName: row.Get<string>("full_name"),
            Position: row.Get<string>("position"),
            BranchId: row.Get<string>("branch_id").Trim(),
            MaskedEmail: row.Get<string>("masked_email"),
            MaskedPhone: row.Get<string>("masked_phone"),
            MaskedCitizenId: row.Get<string>("masked_citizen_id"),
            HiredAt: row.Get<DateTime>("hired_at"),
            Status: row.Get<string>("status")
        );
    }


    // dbo.sp_employee_update_position
    public async Task<EmployeeResponseDto> UpdatePositionAsync (
        long accountId,
        UpdateEmployeePositionRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@new_position"] = request.Position
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_employee_update_position",
            parameters,
            cancellationToken
        );

        return ToEmployee(rows[0]);
    }


    // dbo.sp_employee_update_status
    public async Task<EmployeeResponseDto> UpdateStatusAsync (
        long accountId,
        UpdateEmployeeStatusRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@new_status"] = request.Status  
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_employee_update_status" , 
            parameters ,
            cancellationToken
        );

        return ToEmployee(rows[0]);
    }

    
    //dbo.sp_employee_assign_branch
    public async Task<EmployeeResponseDto>AssignBranchAsync (
        long accountId, 
        AssignBranchRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId , 
            ["@new_branch_id"] = request.BranchId
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_employee_assign_branch",
            parameters,
            cancellationToken
        );

        return ToEmployee(rows[0]);
    }


    // dbo.sp_employee_search: citizenId matches exactly
    public async Task<List<EmployeeSummaryResponseDto>> SearchAsync (
        string? citizenId,
        string? fullName,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@citizen_id"] = citizenId,
            ["@full_name"] = fullName
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_employee_search",
            parameters,
            cancellationToken
        );

        var employees = new List<EmployeeSummaryResponseDto>();

        foreach (var row in rows)
            employees.Add(ToEmployeeSummary(row));

        return employees;
    }
}
