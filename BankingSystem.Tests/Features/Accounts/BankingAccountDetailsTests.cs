using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for GET /api/banking-accounts/{id} (Task 9, spec accounts/02), based on docs/tests/accounts/account.md
public class BankingAccountDetailsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/banking-accounts";
    private const string CustomersUrl = "/api/customers";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public BankingAccountDetailsTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        var connectionString = factory.Services.GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(connectionString);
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

    private async Task<string> CreateCustomerTokenAsync()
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

        return token;
    }

    // A customer with one banking account, opened through the real endpoint
    private async Task<(string Token, long Id, JsonElement Data)> CreateOwnerAsync()
    {
        var token = await CreateCustomerTokenAsync();

        var response = await SendAsync(HttpMethod.Post, AccountsUrl, token,
            new { accountType = "Savings", currency = "VND" });
        response.EnsureSuccessStatusCode();

        var data = await ReadDataAsync(response);
        return (token, data.GetProperty("bankAccountId").GetInt64(), data);
    }

    private Task<HttpResponseMessage> GetAsync(string? token, object id)
    {
        return SendAsync(HttpMethod.Get, $"{AccountsUrl}/{id}", token);
    }

    // ---------- allowed ----------

    // DTL-01
    [Fact]
    public async Task Get_AsOwner_ReturnsSameAccountAsOpened()
    {
        var owner = await CreateOwnerAsync();

        var response = await GetAsync(owner.Token, owner.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(owner.Data.GetRawText(), (await ReadDataAsync(response)).GetRawText());
    }

    // DTL-02
    [Fact]
    public async Task Get_AsEmployee_ReturnsAnyAccount()
    {
        var owner = await CreateOwnerAsync();

        var response = await GetAsync(await CreateTokenAsync("Employee"), owner.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(owner.Data.GetRawText(), (await ReadDataAsync(response)).GetRawText());
    }

    // ---------- refused ----------

    // DTL-03 : changing the id must not reveal someone else's account
    [Fact]
    public async Task Get_AsAnotherCustomer_Returns403WithoutData()
    {
        var owner = await CreateOwnerAsync();
        var stranger = await CreateCustomerTokenAsync();

        var response = await GetAsync(stranger, owner.Id);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        Assert.DoesNotContain(
            owner.Data.GetProperty("bankAccountNumber").GetString()!,
            await response.Content.ReadAsStringAsync());
    }

    // DTL-04
    [Fact]
    public async Task Get_AsAdmin_Returns403()
    {
        var owner = await CreateOwnerAsync();

        var response = await GetAsync(await CreateTokenAsync("Admin"), owner.Id);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
    }

    // DTL-05
    [Fact]
    public async Task Get_WithoutToken_Returns401()
    {
        var owner = await CreateOwnerAsync();

        var response = await GetAsync(null, owner.Id);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // DTL-06
    [Theory]
    [InlineData("Customer", 0L)]
    [InlineData("Customer", long.MaxValue)]
    [InlineData("Employee", -1L)]
    [InlineData("Employee", long.MaxValue)]
    public async Task Get_UnknownId_Returns404(string role, long id)
    {
        var response = await GetAsync(await CreateTokenAsync(role), id);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 320000, "banking_account");
    }

    // DTL-07 : without a profile there is no ownership to prove
    [Fact]
    public async Task Get_CustomerWithoutProfile_Returns404()
    {
        var owner = await CreateOwnerAsync();

        var response = await GetAsync(await CreateTokenAsync(), owner.Id);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 404, "customer");
    }

    // DTL-08 : the route only matches numbers
    [Fact]
    public async Task Get_NonNumericId_Returns404()
    {
        var response = await GetAsync(await CreateTokenAsync("Employee"), "abc");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
