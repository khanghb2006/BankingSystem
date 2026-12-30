using BankingSystem.Api.Data;
using BankingSystem.Api.Features.Users.Dtos;

namespace BankingSystem.Api.Features.Users.Customers;

// One method per stored procedure. It only maps rows to DTO
public class CustomerRepository
{
    private readonly StoredProcedureExecutor m_executor;

    public CustomerRepository(StoredProcedureExecutor executor)
    {
        this.m_executor = executor;
    }


    // dbo.sp_create_customer_profile : one profile per account 
    public async Task<CustomerResponseDto> CreateProfileAsync(
        long accountId,
        CreateCustomerRequestDto request,
        CancellationToken cancellationToken
    )
    {
        
        var parameter = new Dictionary<string , object?> {
            ["@account_id"] = accountId,
            ["@branch_id"] = request.BranchId,
            ["@full_name"] = request.FullName,
            ["@dob"] = request.Dob!.Value.ToDateTime(TimeOnly.MinValue),
            ["@gender"] =  request.Gender,
            ["@citizen_id"] = request.CitizenId,
            ["@address"] = request.Address
        };

        var rows = await m_executor.QueryAsync(
            "dbo.sp_create_customer_profile",
            parameter,
            cancellationToken
        );

        return ToCustomer(rows[0]);
    }


    // dbo.sp_customer_get_profile : no rows means the account has not created profile yet
    public async Task<CustomerResponseDto?> GetProfileAsync (
        long accountId , 
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId  
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_customer_get_profile",
            parameters,
            cancellationToken
        );

        if (rows.Count == 0) return null;

        return ToCustomer(rows[0]);
    }


    // dbo.sp_customer_update_profile : null parameter means keep the current value
    public async Task <CustomerResponseDto> UpdateProfileAsync (
        long accountId,
        UpdateCustomerRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var parameter = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@full_name"] = request.Fullname,
            ["@dob"] = request.Dob?.ToDateTime(TimeOnly.MinValue),
            ["@gender"] = request.Gender,
            ["@address"] = request.Address  
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_customer_update_profile",
            parameter,
            cancellationToken
        );

        return ToCustomer(rows[0]);
    }


    // dbo.sp_customer_search : both parameters are optional
    public async Task<List<CustomerSummaryResponseDto>> SearchAsync(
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
            "dbo.sp_customer_search",
            parameters,
            cancellationToken
        );

        var customers = new List<CustomerSummaryResponseDto>();

        foreach (var row in rows)
            customers.Add(ToCustomerSummary(row));

        return customers;
    }


    // dbo.sp_customer_get_summary
    public async Task<CustomerOverviewResponseDto> GetOveviewAsync (
        string customerId,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@customer_id"] = customerId
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_customer_get_summary",
            parameters,
            cancellationToken
        );

        var row = rows[0];

        return new CustomerOverviewResponseDto (
            CustomerId : row.Get<string>("customer_id").Trim(),
            FullName: row.Get<string>("full_name"),
            MaskedEmail: row.Get<string>("masked_email"),
            MaskedPhoneNumber: row.Get<string>("masked_phone_number"),
            NumberOfBankingAccounts: row.Get<int>("number_of_banking_accounts"),
            NumberOfCards: row.Get<int>("number_of_cards")
        );
    }


    // dbo.sp_customer_assign_branch : returns the customer with the new branch
    public async Task<CustomerResponseDto> AssignBranchAsync(
        string customerId,
        string branchId,
        string employeeId,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@customer_id"] = customerId,
            ["@new_branch_id"] = branchId,
            ["@employee_id"] = employeeId
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_customer_assign_branch",
            parameters,
            cancellationToken
        );

        return ToCustomer(rows[0]);
    }

    private static CustomerSummaryResponseDto ToCustomerSummary (ResultRow row)
    {
        return new CustomerSummaryResponseDto (
            CustomerId: row.Get<string>("customer_id").Trim(),
            FullName: row.Get<string>("full_name"),
            MaskedEmail: row.Get<string>("masked_email"),
            MaskedPhoneNumber: row.Get<string>("masked_phone_number"),
            BranchId: row.Get<string>("branch_id").Trim(),
            CreatedAt: row.Get<DateTime>("created_at"),
            Status: row.Get<string>("status").Trim()
        );    

    }


    // Shared by create, get and update
    private static CustomerResponseDto ToCustomer(ResultRow row)
    {
        return new CustomerResponseDto(
            CustomerId: row.Get<string>("customer_id").Trim(),
            AccountId: row.Get<long>("account_id"),
            Username: row.Get<string>("username"),
            MaskedEmail: row.Get<string>("masked_email"),
            MaskedPhoneNumber: row.Get<string>("masked_phone_number"),
            FullName: row.Get<string>("full_name"),
            Dob: DateOnly.FromDateTime(row.Get<DateTime>("dob")),
            Gender: row.Get<string>("gender"),
            MaskedCitizenId: row.Get<string>("masked_citizen_id"),
            Address: row.Get<string>("address"),
            BranchId: row.Get<string>("branch_id").Trim(),
            CreatedAt: row.Get<DateTime>("created_at"),
            UpdatedAt: row.Get<DateTime?>("updated_at"));
    }
}
