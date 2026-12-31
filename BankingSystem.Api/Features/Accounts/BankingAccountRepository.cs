using BankingSystem.Api.Data;
using BankingSystem.Api.Features.Accounts.Dtos;

namespace BankingSystem.Api.Features.Accounts;

public class BankingAccountRepository
{
    private readonly StoredProcedureExecutor m_executor;

    public BankingAccountRepository (StoredProcedureExecutor executor)
    {
        this.m_executor = executor;
    }


    // dbo.sp_bank_account_create
    public async Task<BankingAccountResponseDto> CreateAsync (
        string customerId,
        CreateBankingAccountRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@customer_id"] = customerId,
            ["@account_type"] = request.AccountType,
            ["@currency"] = request.Currency
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_bank_account_create",
            parameters,
            cancellationToken
        );

        return ToBankingAccount(rows[0]);
    }


    // dbo.sp_bank_account_get_details
    public async Task<BankingAccountResponseDto> GetByIdAsync (
        long bankAccountId,
        CancellationToken cancellation
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@bank_account_id"] = bankAccountId
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_bank_account_get_details",
            parameters,
            cancellation
        );

        return ToBankingAccount(rows[0]);
    }


    // dbo.sp_bank_account_search
    public async Task<List<BankingAccountSummaryResponseDto>> SearchAsync (
        string? bankAccountNumber,
        string? customerId,
        string? accountType,
        string? status, 
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@bank_account_number"] = bankAccountNumber,
            ["@customer_id"] = customerId,
            ["@account_type"] = accountType,
            ["@status"] = status
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_bank_account_search",
            parameters,
            cancellationToken
        );

        var BankingAccount = new List<BankingAccountSummaryResponseDto>();

        foreach (var row in rows)
            BankingAccount.Add(ToSummary(row));

        return BankingAccount;
    }

    
    // dbo.sp_bank_account_update_status
    public async Task<BankingAccountResponseDto> UpdateStatusAsync (
        long bankAccountId,
        string status,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@bank_account_id"] = bankAccountId,
            ["@new_status"] = status
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_bank_account_update_status",
            parameters, 
            cancellationToken
        );

        return ToBankingAccount(rows[0]);
    }


    private static BankingAccountSummaryResponseDto ToSummary (ResultRow row)
    {
        return new BankingAccountSummaryResponseDto (
            BankAccountId: row.Get<long>("bank_account_id"),
            BankAccountNumber: row.Get<string>("bank_account_number").Trim(),
            CustomerId: row.Get<string>("customer_id").Trim(),
            FullName: row.Get<string>("full_name"),
            AccountType: row.Get<string>("account_type"),
            Status: row.Get<string>("status")
        );
    }

    private static BankingAccountResponseDto ToBankingAccount (ResultRow row)
    {
        return new BankingAccountResponseDto (
            BankAccountId: row.Get<long>("bank_account_id"),
            BankAccountNumber: row.Get<string>("bank_account_number").Trim(),
            CustomerId: row.Get<string>("customer_id").Trim(),
            FullName: row.Get<string>("full_name"),
            AccountType: row.Get<string>("account_type"),
            Currency: row.Get<string>("currency"),
            Balance: row.Get<decimal>("balance"),
            AvailableBalance: row.Get<decimal>("available_balance"),
            BranchId: row.Get<string>("branch_id").Trim(),
            BranchName: row.Get<string>("branch_name"),
            OpenedAt: row.Get<DateTime>("opened_at"),
            ClosedAt: row.Get<DateTime?>("closed_at"),
            Status: row.Get<string>("status")
        );
    }
}