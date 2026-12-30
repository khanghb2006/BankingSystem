using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for PUT /api/customers/{customerId}/branch (Task 7, spec users/13), based on docs/tests/users/customer.md section 9
public class CustomerBranchTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/admin/employee-accounts";
    private const string EmployeesUrl = "/api/employees";
    private const string CustomersUrl = "/api/customers";
    private const string MyProfileUrl = "/api/customers/me";
    private const string SeededBranchId = "BR00000001";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public CustomerBranchTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        var connectionString = factory.Services.GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(connectionString);
    }

    // ---------- helpers ----------

    private sealed record Customer(string Token, string CustomerId, Dictionary<string, object?> Body);

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, url) { Content = content };

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }

    private static string RandomDigits(int length)
    {
        var digits = new char[length];

        for (var i = 0; i < length; i++)
            digits[i] = (char)('0' + Random.Shared.Next(10));

        return new string(digits);
    }

    // The role travels inside the token, so sign in after the role was changed
    private async Task<string> CreateTokenAsync(string role)
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);

        if (role != "Customer")
            await m_database.SetAccountRoleAsync(account.AccountId, role);

        return await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);
    }

    // A real employee: the Admin creates the account and the profile through the API
    private async Task<string> CreateEmployeeTokenAsync()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var credentials = ApiTestHelpers.NewRegisterBody();

        var account = await SendAsync(HttpMethod.Post, AccountsUrl, adminToken, JsonContent.Create(credentials));
        account.EnsureSuccessStatusCode();

        using var json = await ApiTestHelpers.ReadBodyAsync(account);

        var profile = new Dictionary<string, object?>
        {
            ["accountId"] = json.RootElement.GetProperty("data").GetProperty("accountId").GetInt64(),
            ["branchId"] = SeededBranchId,
            ["fullName"] = "Tran Van Nhan Vien",
            ["dob"] = "1995-05-20",
            ["gender"] = "Male",
            ["citizenId"] = RandomDigits(12),
            ["address"] = "12 Nguyen Hue, District 1",
            ["position"] = "Teller"
        };

        (await SendAsync(HttpMethod.Post, EmployeesUrl, adminToken, JsonContent.Create(profile)))
            .EnsureSuccessStatusCode();

        return await ApiTestHelpers.LoginForTokenAsync(
            m_client, (string)credentials["username"]!, (string)credentials["password"]!);
    }

    private async Task<Customer> CreateCustomerAsync()
    {
        var token = await CreateTokenAsync("Customer");
        var body = new Dictionary<string, object?>
        {
            ["fullName"] = "Nguyen Van An",
            ["dob"] = "1990-05-17",
            ["gender"] = "Male",
            ["citizenId"] = RandomDigits(12),
            ["address"] = "12 Le Loi, District 1",
            ["branchId"] = SeededBranchId
        };

        var response = await SendAsync(HttpMethod.Post, CustomersUrl, token, JsonContent.Create(body));
        response.EnsureSuccessStatusCode();

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        return new Customer(token, json.RootElement.GetProperty("data").GetProperty("customerId").GetString()!, body);
    }

    private Task<HttpResponseMessage> PutRawAsync(string? token, string customerId, string json)
    {
        return SendAsync(HttpMethod.Put, $"{CustomersUrl}/{customerId}/branch", token,
            new StringContent(json, Encoding.UTF8, "application/json"));
    }

    private Task<HttpResponseMessage> PutBranchAsync(string? token, string customerId, string? branchId)
    {
        return PutRawAsync(token, customerId, JsonSerializer.Serialize(new { branchId }));
    }

    // The customer looks at the profile through the token, the same way a real user would
    private async Task<string> ReadBranchIdAsync(Customer customer)
    {
        var response = await SendAsync(HttpMethod.Get, MyProfileUrl, customer.Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        return json.RootElement.GetProperty("data").GetProperty("branchId").GetString()!;
    }

    // Proves a refused request left the customer at the branch the profile was created with
    private async Task AssertBranchUnchangedAsync(Customer customer)
    {
        Assert.Equal(SeededBranchId, await ReadBranchIdAsync(customer));
    }

    private static Task AssertValidationErrorAsync(HttpResponseMessage response)
    {
        return ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    private static string Tamper(string token)
    {
        var characters = token.ToCharArray();
        var position = token.LastIndexOf('.') + 10;
        characters[position] = characters[position] == 'A' ? 'B' : 'A';

        return new string(characters);
    }

    // ---------- accepted ----------

    // CBR-01 : only the branch changes, sensitive data stays masked
    [Fact]
    public async Task Assign_ValidBranch_ChangesOnlyBranch()
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var customer = await CreateCustomerAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(employeeToken, customer.CustomerId, newBranchId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain((string)customer.Body["citizenId"]!, raw);

        using var json = JsonDocument.Parse(raw);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(newBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal(customer.CustomerId, data.GetProperty("customerId").GetString());
        Assert.Equal(customer.CustomerId.Trim(), customer.CustomerId);
        Assert.Equal(customer.Body["fullName"], data.GetProperty("fullName").GetString());
        Assert.Equal(customer.Body["dob"], data.GetProperty("dob").GetString());
        Assert.Equal(customer.Body["address"], data.GetProperty("address").GetString());
        Assert.NotEqual(JsonValueKind.Null, data.GetProperty("updatedAt").ValueKind);
        Assert.Contains("*", data.GetProperty("maskedEmail").GetString());
        Assert.Contains("*", data.GetProperty("maskedPhoneNumber").GetString());
    }

    // CBR-02 : the customer sees the new branch through GET /me
    [Fact]
    public async Task Assign_ValidBranch_CustomerSeesItInOwnProfile()
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var customer = await CreateCustomerAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        (await PutBranchAsync(employeeToken, customer.CustomerId, newBranchId)).EnsureSuccessStatusCode();

        Assert.Equal(newBranchId, await ReadBranchIdAsync(customer));
    }

    // CBR-03 : moving away and coming back is two valid transfers
    [Fact]
    public async Task Assign_AwayAndBack_ReturnsToOriginalBranch()
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var customer = await CreateCustomerAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var away = await PutBranchAsync(employeeToken, customer.CustomerId, newBranchId);
        var back = await PutBranchAsync(employeeToken, customer.CustomerId, SeededBranchId);

        Assert.Equal(HttpStatusCode.OK, away.StatusCode);
        Assert.Equal(HttpStatusCode.OK, back.StatusCode);
        await AssertBranchUnchangedAsync(customer);
    }

    // CBR-04 : the target comes from the URL only, extra body fields are ignored
    [Fact]
    public async Task Assign_BodyCarriesExtraFields_IgnoresThem()
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var target = await CreateCustomerAsync();
        var other = await CreateCustomerAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutRawAsync(employeeToken, target.CustomerId, JsonSerializer.Serialize(new
        {
            branchId = newBranchId,
            customerId = other.CustomerId,
            employeeId = "EMP9999999",
            fullName = "Someone Else"
        }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(target.CustomerId, data.GetProperty("customerId").GetString());
        Assert.Equal(target.Body["fullName"], data.GetProperty("fullName").GetString());
        await AssertBranchUnchangedAsync(other);
    }

    // ---------- refused ----------

    // CBR-05
    [Fact]
    public async Task Assign_WithoutToken_Returns401()
    {
        var customer = await CreateCustomerAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(null, customer.CustomerId, newBranchId);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertBranchUnchangedAsync(customer);
    }

    // CBR-06
    [Fact]
    public async Task Assign_TamperedToken_Returns401()
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var customer = await CreateCustomerAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(Tamper(employeeToken), customer.CustomerId, newBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Unauthorized, 401, "auth");
        await AssertBranchUnchangedAsync(customer);
    }

    // CBR-07 : not even the owner of the profile, and an Admin has no employee id to act with
    [Theory]
    [InlineData("Customer")]
    [InlineData("Admin")]
    public async Task Assign_AsNonEmployee_Returns403AndChangesNothing(string role)
    {
        var customer = await CreateCustomerAsync();
        var newBranchId = await m_database.CreateBranchAsync();
        var token = role == "Customer" ? customer.Token : await CreateTokenAsync(role);

        var response = await PutBranchAsync(token, customer.CustomerId, newBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        await AssertBranchUnchangedAsync(customer);
    }

    // CBR-08 : the role alone is not enough, the procedure needs the caller's employee id
    [Fact]
    public async Task Assign_EmployeeWithoutProfile_Returns404()
    {
        var token = await CreateTokenAsync("Employee");
        var customer = await CreateCustomerAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(token, customer.CustomerId, newBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 404, "employee");
        await AssertBranchUnchangedAsync(customer);
    }

    // CBR-09
    [Fact]
    public async Task Assign_UnknownCustomer_Returns404()
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(employeeToken, "CIF9999999", newBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 71000, "customer");
    }

    // CBR-10
    [Fact]
    public async Task Assign_UnknownBranch_Returns404()
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var customer = await CreateCustomerAsync();

        var response = await PutBranchAsync(employeeToken, customer.CustomerId, "BR99999999");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 71002, "customer");
        await AssertBranchUnchangedAsync(customer);
    }

    // CBR-11 : a transfer to the current branch is a no-op the procedure rejects
    [Fact]
    public async Task Assign_SameBranch_Returns409()
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var customer = await CreateCustomerAsync();

        var response = await PutBranchAsync(employeeToken, customer.CustomerId, SeededBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 71003, "customer");
        await AssertBranchUnchangedAsync(customer);
    }

    // ---------- invalid data ----------

    // CBR-12 : these never reach the procedure
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"branchId\":null}")]
    [InlineData("{\"branchId\":\"\"}")]
    [InlineData("{\"branchId\":\"   \"}")]
    public async Task Assign_MissingOrBlankBranch_Returns400AndChangesNothing(string json)
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var customer = await CreateCustomerAsync();

        var response = await PutRawAsync(employeeToken, customer.CustomerId, json);

        await AssertValidationErrorAsync(response);
        await AssertBranchUnchangedAsync(customer);
    }

    // CBR-13 : one character over the NCHAR(10) of the procedure parameters
    [Fact]
    public async Task Assign_IdTooLong_Returns400AndChangesNothing()
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var customer = await CreateCustomerAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var longBranch = await PutBranchAsync(employeeToken, customer.CustomerId, new string('B', 11));
        var longCustomer = await PutBranchAsync(employeeToken, new string('C', 11), newBranchId);

        await AssertValidationErrorAsync(longBranch);
        await AssertValidationErrorAsync(longCustomer);
        await AssertBranchUnchangedAsync(customer);
    }

    // CBR-14
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("not json")]
    public async Task Assign_UnreadableBody_Returns400(string json)
    {
        var employeeToken = await CreateEmployeeTokenAsync();
        var customer = await CreateCustomerAsync();

        var response = await PutRawAsync(employeeToken, customer.CustomerId, json);

        await AssertValidationErrorAsync(response);
    }
}
