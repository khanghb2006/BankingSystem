using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for GET /api/banking-accounts (Task 9, spec accounts/03), based on docs/tests/accounts/account.md
public class BankingAccountSearchTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/banking-accounts";
    private const string CustomersUrl = "/api/customers";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;
    private readonly string m_connectionString;

    public BankingAccountSearchTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        this.m_connectionString = factory.Services.GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(m_connectionString);
    }

    // ---------- helpers ----------

    private sealed record Customer(string Token, string CustomerId);

    private sealed record Account(long Id, string Number);

    private sealed record Page(List<JsonElement> Items, int Total)
    {
        public List<string> Numbers =>
            Items.Select(item => item.GetProperty("bankAccountNumber").GetString()!).ToList();
    }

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

    private async Task<Customer> CreateCustomerAsync()
    {
        var token = await CreateTokenAsync();

        var response = await SendAsync(HttpMethod.Post, CustomersUrl, token, new
        {
            fullName = "Nguyen Van An",
            dob = "1990-05-17",
            gender = "Male",
            citizenId = Random.Shared.NextInt64(100_000_000_000, 1_000_000_000_000).ToString(),
            address = "12 Le Loi, District 1",
            branchId = "BR00000001"
        });
        response.EnsureSuccessStatusCode();

        var data = await ReadDataAsync(response);
        return new Customer(token, data.GetProperty("customerId").GetString()!);
    }

    private async Task<Account> OpenAsync(Customer customer, string accountType = "Savings")
    {
        var response = await SendAsync(HttpMethod.Post, AccountsUrl, customer.Token,
            new { accountType, currency = "VND" });
        response.EnsureSuccessStatusCode();

        var data = await ReadDataAsync(response);
        return new Account(
            data.GetProperty("bankAccountId").GetInt64(),
            data.GetProperty("bankAccountNumber").GetString()!);
    }

    private Task<HttpResponseMessage> SearchRawAsync(string? token, string query)
    {
        return SendAsync(HttpMethod.Get, $"{AccountsUrl}{query}", token);
    }

    private async Task<Page> SearchAsync(string token, string query = "")
    {
        var response = await SearchRawAsync(token, query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = (await ReadDataAsync(response)).EnumerateArray().ToList();
        var total = int.Parse(response.Headers.GetValues("X-Total-Count").Single());

        return new Page(items, total);
    }

    // No status endpoint yet (spec accounts/04), so the table is changed directly
    private async Task FreezeAsync(long bankAccountId)
    {
        await using var connection = new SqlConnection(m_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(
            "UPDATE BankingAccount SET status = 'Frozen' WHERE bank_account_id = @id",
            connection);
        command.Parameters.AddWithValue("@id", bankAccountId);

        await command.ExecuteNonQueryAsync();
    }

    // ---------- 1. customers see only their own accounts ----------

    // LST-01
    [Fact]
    public async Task Search_AsCustomer_ReturnsOnlyOwnAccountsWithoutBalance()
    {
        var owner = await CreateCustomerAsync();
        var account = await OpenAsync(owner);
        await OpenAsync(await CreateCustomerAsync());

        var page = await SearchAsync(owner.Token);

        var item = Assert.Single(page.Items);
        Assert.Equal(1, page.Total);

        var keys = item.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal);
        Assert.Equal(
            ["accountType", "bankAccountId", "bankAccountNumber", "customerId", "fullName", "status"], keys);

        Assert.Equal(account.Id, item.GetProperty("bankAccountId").GetInt64());
        Assert.Equal(account.Number, item.GetProperty("bankAccountNumber").GetString());
        Assert.Equal(owner.CustomerId.Trim(), item.GetProperty("customerId").GetString());
    }

    // LST-02 : the query string must not widen what a customer can see
    [Fact]
    public async Task Search_CustomerAsksForSomeoneElse_LeaksNothing()
    {
        var owner = await CreateCustomerAsync();
        var account = await OpenAsync(owner);
        var victim = await CreateCustomerAsync();
        var victimAccount = await OpenAsync(victim);

        var byCustomer = await SearchAsync(owner.Token, $"?customerId={victim.CustomerId}");
        var byNumber = await SearchAsync(owner.Token, $"?number={victimAccount.Number}");

        Assert.Equal([account.Number], byCustomer.Numbers);
        Assert.Empty(byNumber.Items);
        Assert.Equal(0, byNumber.Total);
    }

    // LST-03
    [Fact]
    public async Task Search_CustomerWithoutAccounts_ReturnsEmptyList()
    {
        var customer = await CreateCustomerAsync();

        var page = await SearchAsync(customer.Token);

        Assert.Empty(page.Items);
        Assert.Equal(0, page.Total);
    }

    // LST-04
    [Fact]
    public async Task Search_CustomerWithoutProfile_Returns404()
    {
        var response = await SearchRawAsync(await CreateTokenAsync(), "");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 404, "customer");
    }

    // ---------- 2. staff lookup ----------

    // LST-05
    [Theory]
    [InlineData("Employee")]
    [InlineData("Admin")]
    public async Task Search_AsStaffByCustomerId_ReturnsThatCustomersAccounts(string role)
    {
        var owner = await CreateCustomerAsync();
        var first = await OpenAsync(owner);
        var second = await OpenAsync(owner);

        var page = await SearchAsync(await CreateTokenAsync(role), $"?customerId={owner.CustomerId}");

        Assert.Equal(new[] { first.Number, second.Number }.Order(StringComparer.Ordinal), page.Numbers);
        Assert.Equal(2, page.Total);
    }

    // LST-06 : the number matches partially
    [Fact]
    public async Task Search_AsEmployeeByNumber_FindsFullAndPartialMatch()
    {
        var account = await OpenAsync(await CreateCustomerAsync());
        var token = await CreateTokenAsync("Employee");

        var full = await SearchAsync(token, $"?number={account.Number}");
        var partial = await SearchAsync(token, $"?number={account.Number[2..18]}");

        Assert.Equal([account.Number], full.Numbers);
        Assert.Contains(account.Number, partial.Numbers);
    }

    // LST-07
    [Fact]
    public async Task Search_FilterByTypeAndStatus_ReturnsOnlyMatches()
    {
        var owner = await CreateCustomerAsync();
        var savings = await OpenAsync(owner, "Savings");
        var checking = await OpenAsync(owner, "Checking");
        await FreezeAsync(checking.Id);

        var byType = await SearchAsync(owner.Token, "?type=Savings");
        var byStatus = await SearchAsync(owner.Token, "?status=Frozen");

        Assert.Equal([savings.Number], byType.Numbers);
        Assert.Equal([checking.Number], byStatus.Numbers);
    }

    // LST-08
    [Fact]
    public async Task Search_Paged_ReturnsSliceAndFullTotal()
    {
        var owner = await CreateCustomerAsync();
        var numbers = new List<string>();

        for (var i = 0; i < 3; i++)
            numbers.Add((await OpenAsync(owner)).Number);

        numbers.Sort(StringComparer.Ordinal);

        var second = await SearchAsync(owner.Token, "?page=1&size=2");
        var beyond = await SearchAsync(owner.Token, "?page=5&size=2");

        Assert.Equal([numbers[2]], second.Numbers);
        Assert.Equal(3, second.Total);
        Assert.Empty(beyond.Items);
        Assert.Equal(3, beyond.Total);
    }

    // ---------- 3. refused ----------

    // LST-09 : staff may not list every account in the bank
    [Theory]
    [InlineData("Employee", "")]
    [InlineData("Admin", "")]
    [InlineData("Employee", "?number=&customerId=")]
    [InlineData("Employee", "?type=Savings&status=Active")]
    public async Task Search_AsStaffWithoutCriteria_Returns400(string role, string query)
    {
        var response = await SearchRawAsync(await CreateTokenAsync(role), query);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    // LST-10 : "%" would turn the LIKE search into "match everything"
    [Theory]
    [InlineData("?number=%25")]
    [InlineData("?number=abc")]
    [InlineData("?number=123456789012345678901")]
    [InlineData("?customerId=12345678901")]
    [InlineData("?number=1&type=savings")]
    [InlineData("?number=1&status=Gold")]
    public async Task Search_InvalidQuery_Returns400(string query)
    {
        var response = await SearchRawAsync(await CreateTokenAsync("Employee"), query);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    // LST-11
    [Fact]
    public async Task Search_WithoutToken_Returns401()
    {
        var response = await SearchRawAsync(null, "?number=1");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
