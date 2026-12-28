using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for PUT /api/employees/{accountId}/status (Task 7, spec users/10), based on docs/tests/users/employee.md sections 14-16
public class EmployeeStatusTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/admin/employee-accounts";
    private const string EmployeesUrl = "/api/employees";
    private const string MeUrl = "/api/employees/me";
    private const string SeededBranchId = "BR00000001";
    private const string InitialStatus = "Active";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public EmployeeStatusTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        var connectionString = factory.Services.GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(connectionString);
    }

    // ---------- helpers ----------

    // The role travels inside the token, so sign in after the role was changed
    private async Task<string> CreateTokenAsync(string role)
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);

        if (role != "Customer")
            await m_database.SetAccountRoleAsync(account.AccountId, role);

        return await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);
    }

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

    private static Dictionary<string, object?> NewProfileBody(long accountId)
    {
        return new Dictionary<string, object?>
        {
            ["accountId"] = accountId,
            ["branchId"] = SeededBranchId,
            ["fullName"] = "Tran Van Nhan Vien",
            ["dob"] = "1995-05-20",
            ["gender"] = "Male",
            ["citizenId"] = RandomDigits(12),
            ["address"] = "12 Nguyen Hue, District 1",
            ["position"] = "Teller"
        };
    }

    // Admin step 1 through the real endpoint: an Active Employee account without a profile
    private async Task<(long AccountId, Dictionary<string, object?> Credentials)> CreateEmployeeAccountAsync(string adminToken)
    {
        var credentials = ApiTestHelpers.NewRegisterBody();

        var response = await SendAsync(HttpMethod.Post, AccountsUrl, adminToken, JsonContent.Create(credentials));
        response.EnsureSuccessStatusCode();

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        return (json.RootElement.GetProperty("data").GetProperty("accountId").GetInt64(), credentials);
    }

    private Task<string> LoginAsync(Dictionary<string, object?> credentials)
    {
        return ApiTestHelpers.LoginForTokenAsync(
            m_client, (string)credentials["username"]!, (string)credentials["password"]!);
    }

    // Precondition of most cases: an Admin and an employee that already has a profile
    private async Task<(string AdminToken, string Token, long AccountId, Dictionary<string, object?> Credentials, Dictionary<string, object?> Body)> CreateEmployeeAsync()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var account = await CreateEmployeeAccountAsync(adminToken);
        var body = NewProfileBody(account.AccountId);

        var created = await SendAsync(HttpMethod.Post, EmployeesUrl, adminToken, JsonContent.Create(body));
        created.EnsureSuccessStatusCode();

        return (adminToken, await LoginAsync(account.Credentials), account.AccountId, account.Credentials, body);
    }

    private Task<HttpResponseMessage> PutRawAsync(string? token, long accountId, string json)
    {
        return SendAsync(HttpMethod.Put, $"{EmployeesUrl}/{accountId}/status", token,
            new StringContent(json, Encoding.UTF8, "application/json"));
    }

    private Task<HttpResponseMessage> PutStatusAsync(string? token, long accountId, string? status)
    {
        return PutRawAsync(token, accountId, JsonSerializer.Serialize(new { status }));
    }

    // The employee looks at the profile through the token, the same way a real user would
    private async Task<string> ReadStatusAsync(string employeeToken)
    {
        var response = await SendAsync(HttpMethod.Get, MeUrl, employeeToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        return json.RootElement.GetProperty("data").GetProperty("status").GetString()!;
    }

    // Proves a refused request left the status as the Admin created it
    private async Task AssertStatusUnchangedAsync(string employeeToken)
    {
        Assert.Equal(InitialStatus, await ReadStatusAsync(employeeToken));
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

    // ---------- 14. PUT /api/employees/{accountId}/status : accepted ----------

    // EST-01 : only the status changes
    [Fact]
    public async Task Update_ValidStatus_ChangesOnlyStatus()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutStatusAsync(employee.AdminToken, employee.AccountId, "On Leave");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal("On Leave", data.GetProperty("status").GetString());
        Assert.Equal(employee.AccountId, data.GetProperty("accountId").GetInt64());

        var employeeId = data.GetProperty("employeeId").GetString()!;
        Assert.StartsWith("EMP", employeeId);
        Assert.Equal(employeeId.Trim(), employeeId);

        Assert.Equal(employee.Body["fullName"], data.GetProperty("fullName").GetString());
        Assert.Equal(SeededBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal(employee.Body["position"], data.GetProperty("position").GetString());
        Assert.NotEqual(JsonValueKind.Null, data.GetProperty("updatedAt").ValueKind);
    }

    // EST-02 : the employee sees the new status through GET /me
    [Fact]
    public async Task Update_ValidStatus_EmployeeSeesItInOwnProfile()
    {
        var employee = await CreateEmployeeAsync();

        (await PutStatusAsync(employee.AdminToken, employee.AccountId, "On Leave"))
            .EnsureSuccessStatusCode();

        Assert.Equal("On Leave", await ReadStatusAsync(employee.Token));
    }

    // EST-03 : every status of the lookup table is accepted
    [Theory]
    [InlineData("Active")]
    [InlineData("On Leave")]
    [InlineData("Resigned")]
    public async Task Update_EachKnownStatus_Returns200(string status)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutStatusAsync(employee.AdminToken, employee.AccountId, status);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(status, json.RootElement.GetProperty("data").GetProperty("status").GetString());
    }

    // EST-04 : the procedure does not reject a change to the current status
    [Fact]
    public async Task Update_SameStatus_Returns200()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutStatusAsync(employee.AdminToken, employee.AccountId, InitialStatus);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(InitialStatus, json.RootElement.GetProperty("data").GetProperty("status").GetString());
    }

    // EST-05 : the DTO carries the status only, position and branch in the body are ignored
    [Fact]
    public async Task Update_BodyCarriesProtectedFields_IgnoresThem()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutRawAsync(employee.AdminToken, employee.AccountId,
            "{\"status\":\"On Leave\",\"position\":\"Manager\",\"branchId\":\"BR99999999\"}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal("On Leave", data.GetProperty("status").GetString());
        Assert.Equal("Teller", data.GetProperty("position").GetString());
        Assert.Equal(SeededBranchId, data.GetProperty("branchId").GetString());
    }

    // EST-06 : the employee status never touches the login account
    [Fact]
    public async Task Update_ToResigned_KeepsLoginAccountActive()
    {
        var employee = await CreateEmployeeAsync();

        (await PutStatusAsync(employee.AdminToken, employee.AccountId, "Resigned"))
            .EnsureSuccessStatusCode();

        Assert.Equal("Active", await m_database.GetAccountStatusAsync(employee.AccountId));

        var login = await ApiTestHelpers.LoginAsync(
            m_client, (string)employee.Credentials["username"]!, (string)employee.Credentials["password"]!);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    // EST-07 : the account comes from the URL, so another employee is never touched
    [Fact]
    public async Task Update_OneEmployee_DoesNotChangeAnother()
    {
        var first = await CreateEmployeeAsync();
        var second = await CreateEmployeeAsync();

        (await PutStatusAsync(first.AdminToken, first.AccountId, "Resigned")).EnsureSuccessStatusCode();

        Assert.Equal("Resigned", await ReadStatusAsync(first.Token));
        await AssertStatusUnchangedAsync(second.Token);
    }

    // ---------- 15. PUT /api/employees/{accountId}/status : refused ----------

    // EST-08
    [Fact]
    public async Task Update_WithoutToken_Returns401()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutStatusAsync(null, employee.AccountId, "On Leave");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertStatusUnchangedAsync(employee.Token);
    }

    // EST-09 : not even the employee that owns the profile may change the status
    [Theory]
    [InlineData("Employee")]
    [InlineData("Customer")]
    public async Task Update_AsNonAdmin_Returns403AndChangesNothing(string role)
    {
        var employee = await CreateEmployeeAsync();
        var token = role == "Employee" ? employee.Token : await CreateTokenAsync(role);

        var response = await PutStatusAsync(token, employee.AccountId, "On Leave");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        await AssertStatusUnchangedAsync(employee.Token);
    }

    // EST-10
    [Fact]
    public async Task Update_TamperedToken_Returns401()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutStatusAsync(Tamper(employee.AdminToken), employee.AccountId, "On Leave");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Unauthorized, 401, "auth");
        await AssertStatusUnchangedAsync(employee.Token);
    }

    // EST-11 : "Invalid account ID." is mapped to 404 by the global handler
    [Fact]
    public async Task Update_UnknownAccount_Returns404()
    {
        var adminToken = await CreateTokenAsync("Admin");

        var response = await PutStatusAsync(adminToken, long.MaxValue, "On Leave");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 87000, "employee");
    }

    // EST-12 : the account exists but is a customer
    [Fact]
    public async Task Update_CustomerAccount_Returns409()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var customer = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);

        var response = await PutStatusAsync(adminToken, customer.AccountId, "On Leave");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 87001, "employee");
    }

    // EST-13 : the Admin created the account but not the profile yet
    [Fact]
    public async Task Update_WithoutProfile_Returns409()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var account = await CreateEmployeeAccountAsync(adminToken);

        var response = await PutStatusAsync(adminToken, account.AccountId, "On Leave");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 87003, "employee");
    }

    // EST-14 : the list of statuses lives in the database, so the procedure rejects the value
    [Fact]
    public async Task Update_StatusNotInLookupTable_Returns404()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutStatusAsync(employee.AdminToken, employee.AccountId, "Retired");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 87002, "employee");
        await AssertStatusUnchangedAsync(employee.Token);
    }

    // ---------- 16. PUT /api/employees/{accountId}/status : invalid data ----------

    // EST-15 : missing, null, empty and blank statuses never reach the procedure
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"status\":null}")]
    [InlineData("{\"status\":\"\"}")]
    [InlineData("{\"status\":\"   \"}")]
    public async Task Update_MissingOrBlankStatus_Returns400AndChangesNothing(string json)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutRawAsync(employee.AdminToken, employee.AccountId, json);

        await AssertValidationErrorAsync(response);
        await AssertStatusUnchangedAsync(employee.Token);
    }

    // EST-16 : one character over the NVARCHAR(20) of the procedure parameter
    [Fact]
    public async Task Update_StatusTooLong_Returns400AndChangesNothing()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutStatusAsync(employee.AdminToken, employee.AccountId, new string('a', 21));

        await AssertValidationErrorAsync(response);
        await AssertStatusUnchangedAsync(employee.Token);
    }

    // EST-17
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("not json")]
    public async Task Update_UnreadableBody_Returns400(string json)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutRawAsync(employee.AdminToken, employee.AccountId, json);

        await AssertValidationErrorAsync(response);
    }
}
