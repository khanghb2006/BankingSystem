using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for PUT /api/banking-accounts/{id}/status (Task 9, spec accounts/04), based on docs/tests/accounts/account.md
public class BankingAccountStatusTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/banking-accounts";
    private const string CustomersUrl = "/api/customers";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;
    private readonly string m_connectionString;

    public BankingAccountStatusTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        this.m_connectionString = factory.Services.GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(m_connectionString);
    }

    // ---------- helpers ----------

    // The role travels inside the token, so sign in after the role was changed
    private async Task<string> CreateTokenAsync(string role = "Customer")
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);

        if (role != "Customer")
            await m_database.SetAccountRoleAsync(account.AccountId, role);

        return await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);

        if (body is not null)
            request.Content = JsonContent.Create(body);

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        return json.RootElement.GetProperty("data").Clone();
    }

    // A customer with one empty banking account, opened through the real endpoint
    private async Task<(string Token, long Id)> CreateOwnerAsync()
    {
        var token = await CreateTokenAsync();

        (await SendAsync(HttpMethod.Post, CustomersUrl, token, new
        {
            fullName = "Nguyen Van An",
            dob = "1990-05-17",
            gender = "Male",
            citizenId = Random.Shared.NextInt64(100_000_000_000, 1_000_000_000_000).ToString(),
            address = "12 Le Loi, District 1",
            branchId = "BR00000001"
        })).EnsureSuccessStatusCode();

        var response = await SendAsync(HttpMethod.Post, AccountsUrl, token,
            new { accountType = "Savings", currency = "VND" });
        response.EnsureSuccessStatusCode();

        return (token, (await ReadDataAsync(response)).GetProperty("bankAccountId").GetInt64());
    }

    private Task<HttpResponseMessage> UpdateAsync(string? token, long id, string? status)
    {
        return SendAsync(HttpMethod.Put, $"{AccountsUrl}/{id}/status", token, new { status });
    }

    private async Task<JsonElement> UpdateOkAsync(string token, long id, string status)
    {
        var response = await UpdateAsync(token, id, status);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync(response);
    }

    // Reads the account back through the API to prove what was really stored
    private async Task<string?> ReadStatusAsync(string ownerToken, long id)
    {
        var response = await SendAsync(HttpMethod.Get, $"{AccountsUrl}/{id}", ownerToken);
        response.EnsureSuccessStatusCode();

        return (await ReadDataAsync(response)).GetProperty("status").GetString();
    }

    // No deposit endpoint yet (Task 10), so the table is changed directly
    private async Task SetBalanceAsync(long bankAccountId, decimal balance, decimal availableBalance)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(
            @"UPDATE BankingAccount SET balance = @balance, available_balance = @available
              WHERE bank_account_id = @id",
            connection);
        command.Parameters.AddWithValue("@balance", balance);
        command.Parameters.AddWithValue("@available", availableBalance);
        command.Parameters.AddWithValue("@id", bankAccountId);

        await command.ExecuteNonQueryAsync();
    }

    // ---------- 1. allowed changes ----------

    // STS-01
    [Fact]
    public async Task Update_EmployeeFreezes_ReturnsFrozenAccount()
    {
        var owner = await CreateOwnerAsync();

        var data = await UpdateOkAsync(await CreateTokenAsync("Employee"), owner.Id, "Frozen");

        Assert.Equal(13, data.EnumerateObject().Count());
        Assert.Equal(owner.Id, data.GetProperty("bankAccountId").GetInt64());
        Assert.Equal("Frozen", data.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("closedAt").ValueKind);
        Assert.Equal("Frozen", await ReadStatusAsync(owner.Token, owner.Id));
    }

    // STS-02
    [Fact]
    public async Task Update_AdminReactivatesFrozenAccount_ReturnsActive()
    {
        var owner = await CreateOwnerAsync();
        var admin = await CreateTokenAsync("Admin");
        await UpdateOkAsync(admin, owner.Id, "Frozen");

        var data = await UpdateOkAsync(admin, owner.Id, "Active");

        Assert.Equal("Active", data.GetProperty("status").GetString());
    }

    // STS-03
    [Theory]
    [InlineData("Active")]
    [InlineData("Frozen")]
    public async Task Update_CloseEmptyAccount_SetsClosedAt(string from)
    {
        var owner = await CreateOwnerAsync();
        var employee = await CreateTokenAsync("Employee");
        await UpdateOkAsync(employee, owner.Id, from);

        var data = await UpdateOkAsync(employee, owner.Id, "Closed");

        Assert.Equal("Closed", data.GetProperty("status").GetString());

        var closedAt = data.GetProperty("closedAt").GetString()!;
        Assert.DoesNotContain("+", closedAt);
        Assert.False(closedAt.EndsWith('Z'));
    }

    // STS-04 : only closing needs an empty account
    [Fact]
    public async Task Update_FreezeAccountWithMoney_IsAllowed()
    {
        var owner = await CreateOwnerAsync();
        await SetBalanceAsync(owner.Id, 100m, 100m);

        var data = await UpdateOkAsync(await CreateTokenAsync("Employee"), owner.Id, "Frozen");

        Assert.Equal("Frozen", data.GetProperty("status").GetString());
        Assert.Equal("100.00", data.GetProperty("balance").GetString());
    }

    // ---------- 2. business rules ----------

    // STS-05 : "Closed" is final
    [Theory]
    [InlineData("Active")]
    [InlineData("Frozen")]
    [InlineData("Closed")]
    public async Task Update_ClosedAccount_Returns409(string status)
    {
        var owner = await CreateOwnerAsync();
        var employee = await CreateTokenAsync("Employee");
        await UpdateOkAsync(employee, owner.Id, "Closed");

        var response = await UpdateAsync(employee, owner.Id, status);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 340030, "banking_account");
        Assert.Equal("Closed", await ReadStatusAsync(owner.Token, owner.Id));
    }

    // STS-06 : held money (available 0) still counts as money
    [Theory]
    [InlineData(100, 100)]
    [InlineData(100, 0)]
    public async Task Update_CloseAccountWithMoney_Returns409(int balance, int availableBalance)
    {
        var owner = await CreateOwnerAsync();
        await SetBalanceAsync(owner.Id, balance, availableBalance);

        var response = await UpdateAsync(await CreateTokenAsync("Employee"), owner.Id, "Closed");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 340040, "banking_account");
        Assert.Equal("Active", await ReadStatusAsync(owner.Token, owner.Id));
    }

    // ---------- 3. refused ----------

    // STS-07 : not even the owner may change the status
    [Fact]
    public async Task Update_AsCustomer_Returns403AndKeepsStatus()
    {
        var owner = await CreateOwnerAsync();

        var response = await UpdateAsync(owner.Token, owner.Id, "Frozen");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        Assert.Equal("Active", await ReadStatusAsync(owner.Token, owner.Id));
    }

    // STS-08
    [Fact]
    public async Task Update_WithoutToken_Returns401()
    {
        var owner = await CreateOwnerAsync();

        var response = await UpdateAsync(null, owner.Id, "Frozen");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Active", await ReadStatusAsync(owner.Token, owner.Id));
    }

    // STS-09 : a null value stands for a missing field
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("frozen")]
    [InlineData("Locked")]
    public async Task Update_InvalidStatus_Returns400(string? status)
    {
        var owner = await CreateOwnerAsync();

        var response = await UpdateAsync(await CreateTokenAsync("Employee"), owner.Id, status);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
        Assert.Equal("Active", await ReadStatusAsync(owner.Token, owner.Id));
    }

    // STS-10
    [Theory]
    [InlineData(0L)]
    [InlineData(long.MaxValue)]
    public async Task Update_UnknownId_Returns404(long id)
    {
        var response = await UpdateAsync(await CreateTokenAsync("Employee"), id, "Frozen");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 340000, "banking_account");
    }
}
