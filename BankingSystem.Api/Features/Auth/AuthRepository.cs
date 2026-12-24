using BankingSystem.Api.Data;
using BankingSystem.Api.Features.Auth.Dtos;
using BankingSystem.Api.Features.Users;

namespace BankingSystem.Api.Features.Auth;
/*
    One method per stored procedure. It only maps rows to object : hashing, OTP delivery
        and bussiness flow belong to AuthService.
*/
public class AuthRepository
{
    private readonly StoredProcedureExecutor m_executor;

    public AuthRepository(StoredProcedureExecutor executor)
    {
        m_executor = executor;
    }

    // dbo.sp_account_register
    public async Task<AccountResponseDto> RegisterAsync (
        string username,
        string email,
        string phoneNumber,
        string passwordHash,
        CancellationToken cancellationToken)
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@username"] = username,
            ["@email"] = email,
            ["@phone_number"] = phoneNumber,
            ["@password"] = passwordHash
        };

        var rows = await m_executor.QueryAsync(
            "dbo.sp_account_register",
            parameters,
            cancellationToken
        );

        return ToAccount(rows[0]);
    }

    // dbo.sp_otp_generate_otpcode
    public async Task<IssuedOtp> GenerateOtpAsync(
        long accountId,
        string purpose,
        CancellationToken cancellationToken)
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@purpose"] = purpose
        };

        var rows = await m_executor.QueryAsync(
            "dbo.sp_otp_generate_otpcode",
            parameters,
            cancellationToken
        );

        return ToIssuedOtp(rows[0]);
    }

    // dbo.sp_otp_verify
    public async Task<AccountResponseDto> VerifyOtpAsync(
        long accountId,
        string otpCode,
        string purpose,
        CancellationToken cancellationToken)
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@otp_code"] = otpCode,
            ["@purpose"] = purpose
        };

        var rows = await m_executor.QueryAsync(
            "dbo.sp_otp_verify",
            parameters,
            cancellationToken
        );

        return ToAccount(rows[0]);
    }

    // dbo.sp_account_activate: 
    public async Task<AccountResponseDto> ActivateAsync(
        long accountId,
        CancellationToken cancellationToken)
    {
        var parameters = new Dictionary<string, object?>
        {
            ["@account_id"] = accountId
        };

        var rows = await m_executor.QueryAsync(
            "dbo.sp_account_activate",
            parameters,
            cancellationToken);

        return ToAccount(rows[0]);
    }


    // dbo.sp_account_get_credentials : null means the username does not exits
    public async Task<AccountCredentials?> GetCredentialsAsync (
        string username,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@username"] = username
        };

        return await QueryCredentialsAsync(parameters , cancellationToken);    
    }


    // dbo.sp_account_get_credentials by id : null means the account no longer exists
    public async Task<AccountCredentials?> GetCredentialsByIdAsync (
        long accountId,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId
        };

        return await QueryCredentialsAsync(parameters , cancellationToken);
    }


    // dbo.sp_login_history_create : every attempt on a existing account leaves a trace
    public async Task CreateLoginHistoryAsync(
        long accountId , 
        string ipAddress,
        string device,
        string loginStatus,
        CancellationToken cancellationToken
    )
    {
        var parameter = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@ip_address"] = ipAddress,
            ["@device"] = device,
            ["@login_status"] = loginStatus
        };

        await m_executor.QueryAsync(
            "dbo.sp_login_history_create",
            parameter,
            cancellationToken
        );
    }


    // The proc accepts either key, so both lookups share one cell and one row
    private async Task<AccountCredentials?> QueryCredentialsAsync (
        Dictionary<string , object?> parameters,
        CancellationToken cancellationToken
    )
    {
        var rows = await m_executor.QueryAsync(
            "dbo.sp_account_get_credentials",
            parameters,
            cancellationToken
        );

        if (rows.Count == 0) return null;

        var row = rows[0];

        return new AccountCredentials(
            AccountId : row.Get<long>("account_id"),
            Username : row.Get<string>("username"),
            PasswordHash : row.Get<string>("password_hash"),
            Role : row.Get<string>("role"),
            Status : row.Get<string>("status"),
            Email : row.Get<string>("email"),
            PhoneNumber : row.Get<string>("phone_number"),
            CreatedAt : row.Get<DateTime>("created_at"),
            UpdatedAt : row.Get<DateTime?>("updated_at")
        );
    }

    private static AccountResponseDto ToAccount(ResultRow row)
    {
        return new AccountResponseDto(
            AccountId: row.Get<long>("account_id"),
            Username: row.Get<string>("username"),
            Email: row.Get<string>("email"),
            PhoneNumber: row.Get<string>("phone_number"),
            Role: row.Get<string>("role"),
            Status: row.Get<string>("status"),
            CreatedAt: row.Get<DateTime>("created_at"),
            UpdatedAt: row.Get<DateTime?>("updated_at"));
    }


    // dbo.sp_account_change_password : both values are hashes never plaintex
    public async Task <PasswordUpdatedResponseDto> ChangePasswordAsync (
        long accountId,
        string currentPasswordHash,
        string newPasswordHash,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@old_password"] = currentPasswordHash,
            ["@new_password"] = newPasswordHash
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_account_change_password",
            parameters,
            cancellationToken
        );

        var row = rows[0];

        return new PasswordUpdatedResponseDto (
            AccountId : row.Get<long>("account_id"),
            UpdatedAt : row.Get<DateTime>("updated_at")
        );
    }

    // dbo.sp_account_reset_password : the proc itself checks that the code was verified
    public async Task<PasswordUpdatedResponseDto> ResetPasswordAsync (
        long accountId,
        string otpCode,
        string newPasswordHash,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@otp_code"] = otpCode,
            ["@new_password"] = newPasswordHash
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_account_reset_password",
            parameters,
            cancellationToken
        );

        var row = rows[0];

        return new PasswordUpdatedResponseDto (
            AccountId : row.Get<long>("account_id"),
            UpdatedAt : row.Get<DateTime>("updated_at")
        );
    }

    // dob.sp_account_change_image : the proc reject accounts that are not Active
    public async Task<ImageUpdatedResponseDto> ChangeImageAsync (
        long accountId,
        string imageUrl,
        CancellationToken cancellationToken
    )
    {
        var parameters = new Dictionary<string , object?>
        {
            ["@account_id"] = accountId,
            ["@image_url"] = imageUrl
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_account_change_image",
            parameters,
            cancellationToken
        );

        var row = rows[0];

        return new ImageUpdatedResponseDto (
            AccountId : row.Get<long>("account_id"),
            ImageUrl : row.Get<string>("image_url"),
            UpdatedAt : row.Get<DateTime>("updated_at")
        );
    }


    // dbo.sp_admin_create_employee_account
    public async Task<AccountResponseDto> CreateEmployeeAccountAsync (
        string username,
        string email,
        string phoneNumber,
        string passwordHash,
        CancellationToken cancellationToken
    )
    {
        
        var parameters = new Dictionary<string , object?>
        {
            ["@username"] = username,
            ["@email"] = email,
            ["@phone_number"] = phoneNumber,
            ["@password"] = passwordHash  
        };

        var rows = await m_executor.QueryAsync (
            "dbo.sp_admin_create_employee_account",
            parameters,
            cancellationToken
        );

        return ToAccount(rows[0]);
    }

    private static IssuedOtp ToIssuedOtp(ResultRow row)
    {
        return new IssuedOtp(
            OtpId: row.Get<long>("otp_id"),
            ExpiresAt: row.Get<DateTime>("expired_at"),
            OtpCode: row.Get<string>("otp_code"));
    }
}