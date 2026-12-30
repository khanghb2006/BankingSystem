using Microsoft.Data.SqlClient;

namespace BankingSystem.Tests;


/* 
    Read the real database directly only to verify what the API must never reveal
    Test code only: production code changes data through stored procedures alone
*/
public class TestDatabase
{
    private readonly string m_connectionString;

    public TestDatabase(string connectionString)
    {
        this.m_connectionString = connectionString;
    }

    // The hash stored for an account. The API never returns it
    public async Task<string> GetPasswordHashAsync(long accountId)
    {
        return await ScalarAsync<string> (
            "SELECT password_hash FROM Account WHERE account_id = @accountId",
            accountId
        );
    }

    public async Task<string> GetPhoneNumberAsync(long accountId)
    {
        return await ScalarAsync<string> (
            "SELECT phone_number FROM Account WHERE account_id = @accountId",
            accountId
        );
    }

    public async Task<string> GetAccountStatusAsync(long accountId)
    {
        return await ScalarAsync<string> (
            "SELECT status FROM Account WHERE account_id = @accountId",
            accountId
        );
    }

    public async Task<string> GetLatestUnverifiedOtpCodeAsync(long accountId , string purpose)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand (
            @"  SELECT TOP 1 otp_code
                FROM OTP
                WHERE account_id = @accountId 
                    AND purpose = @purpose 
                    AND verified = 0
                ORDER BY otp_id DESC",
            connection
        );
        command.Parameters.AddWithValue("@accountId" , accountId);
        command.Parameters.AddWithValue("@purpose" , purpose);

        return (string)(await command.ExecuteScalarAsync())!;
    }
    
    // Whether the newest OTP of this account has been accepted by the verify endpoint
    public async Task<bool> IsLastestVerifiedAsync(long accountId , string purpose)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(
            @"  SELECT TOP 1 verified
                FROM OTP
                WHERE account_id = @accountId
                    AND purpose = @purpose
                ORDER BY otp_id DESC",
            connection
        );
        command.Parameters.AddWithValue("@accountId" , accountId);
        command.Parameters.AddWithValue("@purpose" , purpose);

        return (bool)(await command.ExecuteScalarAsync())!;
    }


    // Waiting out the real lifetime is too slow, so the expiry is moved into the past
    public async Task ExpireOtpAsync(long accountId)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(
            @"  UPDATE OTP
                SET expired_at = DATEADD(MINUTE , -1 , GETDATE())
                WHERE account_id = @accountId",
            connection
        );

        command.Parameters.AddWithValue("@accountId" , accountId);

        await command.ExecuteNonQueryAsync();
    }


    // Proves a rejected request left no OTP behind
    public async Task<int> CountOtpAsync(long accountId)
    {
        return await ScalarAsync<int> (
            "SELECT COUNT(*) FROM OTP WHERE account_id = @accountId",
            accountId
        );
    }


    public async Task<int> CountLoginHistoryAsync(long accountId , string status)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(
            "SELECT COUNT(*) FROM LoginHistory WHERE account_id = @accountId AND login_status = @status",
            connection
        );

        command.Parameters.AddWithValue("@accountId" , accountId);
        command.Parameters.AddWithValue("@status" , status);

        return (int) (await command.ExecuteScalarAsync())!;
    }


    // Admin locking arrives in task19, until the the status is changed directly
    public async Task SetAccountStatusAsync(long accountId , string status)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand (
            "UPDATE Account SET status = @status WHERE account_id = @accountId",
            connection
        );

        command.Parameters.AddWithValue("@accountId" , accountId);
        command.Parameters.AddWithValue("@status" , status);

        await command.ExecuteScalarAsync();
    }


    // Admin creates employee accounts only in task 7, until then the role is changed directly
    public async Task SetAccountRoleAsync(long accountId , string role)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand (
            "UPDATE Account SET role = @role WHERE account_id = @accountId",
            connection
        );

        command.Parameters.AddWithValue("@accountId" , accountId);
        command.Parameters.AddWithValue("@role" , role);

        await command.ExecuteNonQueryAsync();
    }


    // Proves a refused request left no profile behind
    public async Task<int> CountCustomerProfilesAsync(long accountId)
    {
        return await ScalarAsync<int> (
            "SELECT COUNT(*) FROM Customer WHERE account_id = @accountId",
            accountId
        );
    }


    // Proves a refused request left no employee profile behind
    public async Task<int> CountEmployeeProfilesAsync(long accountId)
    {
        return await ScalarAsync<int> (
            "SELECT COUNT(*) FROM Employee WHERE account_id = @accountId",
            accountId
        );
    }


    // The employee response does not carry the address, so tests read it from the table
    public async Task<string> GetEmployeeAddressAsync(long accountId)
    {
        return await ScalarAsync<string> (
            "SELECT address FROM Employee WHERE account_id = @accountId",
            accountId
        );
    }


    // Branch creation arrives in task 8, until then a second branch is made through the procedure
    public async Task<string> CreateBranchAsync()
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand("dbo.sp_branch_create" , connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@branch_name" , "Test branch " + Guid.NewGuid().ToString("N")[..8]);
        command.Parameters.AddWithValue("@address" , "1 Test Street");
        command.Parameters.AddWithValue("@phone_number" , "0900000000");

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        return reader.GetString(reader.GetOrdinal("branch_id")).Trim();
    }


    public async Task<LoginHistoryEntry?> GetLatestLoginHistoryAsync(long accountId)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand (
            @"SELECT TOP 1 login_status , ip_address , device
            FROM LoginHistory
            WHERE account_id = @accountId
            ORDER BY login_id DESC",
            connection
        );

        command.Parameters.AddWithValue("@accountId" , accountId);

        await using var reader = await command.ExecuteReaderAsync();

        if(!await reader.ReadAsync()) return null;

        return new LoginHistoryEntry (
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2)
        );
    }


    private async Task<T> ScalarAsync<T>(string sql , long accountId)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql , connection);
        command.Parameters.AddWithValue("@accountId" , accountId);

        var result = await command.ExecuteScalarAsync();
        return (T)result!;
    }
}