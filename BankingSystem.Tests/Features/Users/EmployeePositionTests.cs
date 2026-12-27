using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for PUT /api/employees/{accountId}/position (Task 7, spec users/09), based on docs/tests/users/employee.md sections 11-13
public class EmployeePositionTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/admin/employee-accounts";
    private const string EmployeesUrl = "/api/employees";
    private const string MeUrl = "/api/employees/me";
    private const string SeededBranchId = "BR00000001";
    private const string InitialPosition = "Teller";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public EmployeePositionTests(WebApplicationFactory<Program> factory)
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
            ["position"] = InitialPosition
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
    private async Task<(string AdminToken, string Token, long AccountId, Dictionary<string, object?> Body)> CreateEmployeeAsync()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var account = await CreateEmployeeAccountAsync(adminToken);
        var body = NewProfileBody(account.AccountId);

        var created = await SendAsync(HttpMethod.Post, EmployeesUrl, adminToken, JsonContent.Create(body));
        created.EnsureSuccessStatusCode();

        return (adminToken, await LoginAsync(account.Credentials), account.AccountId, body);
    }

    private Task<HttpResponseMessage> PutRawAsync(string? token, long accountId, string json)
    {
        return SendAsync(HttpMethod.Put, $"{EmployeesUrl}/{accountId}/position", token,
            new StringContent(json, Encoding.UTF8, "application/json"));
    }

    private Task<HttpResponseMessage> PutPositionAsync(string? token, long accountId, string? position)
    {
        return PutRawAsync(token, accountId, JsonSerializer.Serialize(new { position }));
    }

    // The employee looks at the profile through the token, the same way a real user would
    private async Task<string> ReadPositionAsync(string employeeToken)
    {
        var response = await SendAsync(HttpMethod.Get, MeUrl, employeeToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        return json.RootElement.GetProperty("data").GetProperty("position").GetString()!;
    }

    // Proves a refused request left the position as the Admin created it
    private async Task AssertPositionUnchangedAsync(string employeeToken)
    {
        Assert.Equal(InitialPosition, await ReadPositionAsync(employeeToken));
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

    // ---------- 11. PUT /api/employees/{accountId}/position : accepted ----------

    // EPO-01 : only the position changes
    [Fact]
    public async Task Update_ValidPosition_ChangesOnlyPosition()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutPositionAsync(employee.AdminToken, employee.AccountId, "Loan Officer");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal("Loan Officer", data.GetProperty("position").GetString());
        Assert.Equal(employee.AccountId, data.GetProperty("accountId").GetInt64());

        var employeeId = data.GetProperty("employeeId").GetString()!;
        Assert.StartsWith("EMP", employeeId);
        Assert.Equal(employeeId.Trim(), employeeId);

        Assert.Equal(employee.Body["fullName"], data.GetProperty("fullName").GetString());
        Assert.Equal(SeededBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, data.GetProperty("updatedAt").ValueKind);
    }

    // EPO-02 : the employee sees the new position through GET /me
    [Fact]
    public async Task Update_ValidPosition_EmployeeSeesItInOwnProfile()
    {
        var employee = await CreateEmployeeAsync();

        (await PutPositionAsync(employee.AdminToken, employee.AccountId, "Loan Officer"))
            .EnsureSuccessStatusCode();

        Assert.Equal("Loan Officer", await ReadPositionAsync(employee.Token));
    }

    // EPO-03 : every position of the lookup table is accepted
    [Theory]
    [InlineData("Manager")]
    [InlineData("Teller")]
    [InlineData("Loan Officer")]
    [InlineData("Customer Service")]
    public async Task Update_EachKnownPosition_Returns200(string position)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutPositionAsync(employee.AdminToken, employee.AccountId, position);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(position, json.RootElement.GetProperty("data").GetProperty("position").GetString());
    }

    // EPO-04 : the procedure does not reject a change to the current position
    [Fact]
    public async Task Update_SamePosition_Returns200()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutPositionAsync(employee.AdminToken, employee.AccountId, InitialPosition);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(InitialPosition, json.RootElement.GetProperty("data").GetProperty("position").GetString());
    }

    // EPO-05 : the DTO carries the position only, branch and status in the body are ignored
    [Fact]
    public async Task Update_BodyCarriesProtectedFields_IgnoresThem()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutRawAsync(employee.AdminToken, employee.AccountId,
            "{\"position\":\"Manager\",\"branchId\":\"BR99999999\",\"status\":\"Resigned\"}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal("Manager", data.GetProperty("position").GetString());
        Assert.Equal(SeededBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());
    }

    // EPO-06 : the account comes from the URL, so another employee is never touched
    [Fact]
    public async Task Update_OneEmployee_DoesNotChangeAnother()
    {
        var first = await CreateEmployeeAsync();
        var second = await CreateEmployeeAsync();

        (await PutPositionAsync(first.AdminToken, first.AccountId, "Manager")).EnsureSuccessStatusCode();

        Assert.Equal("Manager", await ReadPositionAsync(first.Token));
        await AssertPositionUnchangedAsync(second.Token);
    }

    // ---------- 12. PUT /api/employees/{accountId}/position : refused ----------

    // EPO-07
    [Fact]
    public async Task Update_WithoutToken_Returns401()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutPositionAsync(null, employee.AccountId, "Manager");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertPositionUnchangedAsync(employee.Token);
    }

    // EPO-08 : not even the employee that owns the profile may change the position
    [Theory]
    [InlineData("Employee")]
    [InlineData("Customer")]
    public async Task Update_AsNonAdmin_Returns403AndChangesNothing(string role)
    {
        var employee = await CreateEmployeeAsync();
        var token = role == "Employee" ? employee.Token : await CreateTokenAsync(role);

        var response = await PutPositionAsync(token, employee.AccountId, "Manager");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        await AssertPositionUnchangedAsync(employee.Token);
    }

    // EPO-09
    [Fact]
    public async Task Update_TamperedToken_Returns401()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutPositionAsync(Tamper(employee.AdminToken), employee.AccountId, "Manager");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Unauthorized, 401, "auth");
        await AssertPositionUnchangedAsync(employee.Token);
    }

    // EPO-10 : "Invalid account ID." is mapped to 404 by the global handler
    [Fact]
    public async Task Update_UnknownAccount_Returns404()
    {
        var adminToken = await CreateTokenAsync("Admin");

        var response = await PutPositionAsync(adminToken, long.MaxValue, "Manager");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 85000, "employee");
    }

    // EPO-11 : the account exists but is a customer
    [Fact]
    public async Task Update_CustomerAccount_Returns409()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var customer = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);

        var response = await PutPositionAsync(adminToken, customer.AccountId, "Manager");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 85001, "employee");
    }

    // EPO-12 : the Admin created the account but not the profile yet
    [Fact]
    public async Task Update_WithoutProfile_Returns409()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var account = await CreateEmployeeAccountAsync(adminToken);

        var response = await PutPositionAsync(adminToken, account.AccountId, "Manager");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 85003, "employee");
    }

    // EPO-13 : the list of positions lives in the database, so the procedure rejects the value
    [Fact]
    public async Task Update_PositionNotInLookupTable_Returns404()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutPositionAsync(employee.AdminToken, employee.AccountId, "Director");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 85002, "employee");
        await AssertPositionUnchangedAsync(employee.Token);
    }

    // ---------- 13. PUT /api/employees/{accountId}/position : invalid data ----------

    // EPO-14 : missing, null, empty and blank positions never reach the procedure
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"position\":null}")]
    [InlineData("{\"position\":\"\"}")]
    [InlineData("{\"position\":\"   \"}")]
    public async Task Update_MissingOrBlankPosition_Returns400AndChangesNothing(string json)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutRawAsync(employee.AdminToken, employee.AccountId, json);

        await AssertValidationErrorAsync(response);
        await AssertPositionUnchangedAsync(employee.Token);
    }

    // EPO-15 : one character over the VARCHAR(50) of the procedure parameter
    [Fact]
    public async Task Update_PositionTooLong_Returns400AndChangesNothing()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutPositionAsync(employee.AdminToken, employee.AccountId, new string('a', 51));

        await AssertValidationErrorAsync(response);
        await AssertPositionUnchangedAsync(employee.Token);
    }

    // EPO-16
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
