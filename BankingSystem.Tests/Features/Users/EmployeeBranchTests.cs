using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for PUT /api/employees/{accountId}/branch (Task 7, spec users/11), based on docs/tests/users/employee.md sections 17-19
public class EmployeeBranchTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/admin/employee-accounts";
    private const string EmployeesUrl = "/api/employees";
    private const string MeUrl = "/api/employees/me";
    private const string SeededBranchId = "BR00000001";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public EmployeeBranchTests(WebApplicationFactory<Program> factory)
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

    // Precondition of most cases: an Admin and an employee that already has a profile at the seeded branch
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
        return SendAsync(HttpMethod.Put, $"{EmployeesUrl}/{accountId}/branch", token,
            new StringContent(json, Encoding.UTF8, "application/json"));
    }

    private Task<HttpResponseMessage> PutBranchAsync(string? token, long accountId, string? branchId)
    {
        return PutRawAsync(token, accountId, JsonSerializer.Serialize(new { branchId }));
    }

    // The employee looks at the profile through the token, the same way a real user would
    private async Task<string> ReadBranchIdAsync(string employeeToken)
    {
        var response = await SendAsync(HttpMethod.Get, MeUrl, employeeToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        return json.RootElement.GetProperty("data").GetProperty("branchId").GetString()!;
    }

    // Proves a refused request left the employee at the branch the Admin created the profile with
    private async Task AssertBranchUnchangedAsync(string employeeToken)
    {
        Assert.Equal(SeededBranchId, await ReadBranchIdAsync(employeeToken));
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

    // ---------- 17. PUT /api/employees/{accountId}/branch : accepted ----------

    // EBR-01 : only the branch changes
    [Fact]
    public async Task Assign_ValidBranch_ChangesOnlyBranch()
    {
        var employee = await CreateEmployeeAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(employee.AdminToken, employee.AccountId, newBranchId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(newBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal(employee.AccountId, data.GetProperty("accountId").GetInt64());

        var employeeId = data.GetProperty("employeeId").GetString()!;
        Assert.StartsWith("EMP", employeeId);
        Assert.Equal(employeeId.Trim(), employeeId);

        Assert.Equal(employee.Body["fullName"], data.GetProperty("fullName").GetString());
        Assert.Equal(employee.Body["position"], data.GetProperty("position").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, data.GetProperty("updatedAt").ValueKind);
    }

    // EBR-02 : the employee sees the new branch through GET /me
    [Fact]
    public async Task Assign_ValidBranch_EmployeeSeesItInOwnProfile()
    {
        var employee = await CreateEmployeeAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        (await PutBranchAsync(employee.AdminToken, employee.AccountId, newBranchId))
            .EnsureSuccessStatusCode();

        Assert.Equal(newBranchId, await ReadBranchIdAsync(employee.Token));
    }

    // EBR-03 : moving away and coming back is two valid transfers
    [Fact]
    public async Task Assign_AwayAndBack_ReturnsToOriginalBranch()
    {
        var employee = await CreateEmployeeAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        (await PutBranchAsync(employee.AdminToken, employee.AccountId, newBranchId))
            .EnsureSuccessStatusCode();
        (await PutBranchAsync(employee.AdminToken, employee.AccountId, SeededBranchId))
            .EnsureSuccessStatusCode();

        await AssertBranchUnchangedAsync(employee.Token);
    }

    // EBR-04 : the DTO carries the branch only, position and status in the body are ignored
    [Fact]
    public async Task Assign_BodyCarriesProtectedFields_IgnoresThem()
    {
        var employee = await CreateEmployeeAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutRawAsync(employee.AdminToken, employee.AccountId,
            $"{{\"branchId\":\"{newBranchId}\",\"position\":\"Manager\",\"status\":\"Resigned\"}}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(newBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal("Teller", data.GetProperty("position").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());
    }

    // EBR-05 : the account comes from the URL, so another employee is never touched
    [Fact]
    public async Task Assign_OneEmployee_DoesNotChangeAnother()
    {
        var first = await CreateEmployeeAsync();
        var second = await CreateEmployeeAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        (await PutBranchAsync(first.AdminToken, first.AccountId, newBranchId)).EnsureSuccessStatusCode();

        Assert.Equal(newBranchId, await ReadBranchIdAsync(first.Token));
        await AssertBranchUnchangedAsync(second.Token);
    }

    // ---------- 18. PUT /api/employees/{accountId}/branch : refused ----------

    // EBR-06
    [Fact]
    public async Task Assign_WithoutToken_Returns401()
    {
        var employee = await CreateEmployeeAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(null, employee.AccountId, newBranchId);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertBranchUnchangedAsync(employee.Token);
    }

    // EBR-07 : not even the employee that owns the profile may change the branch
    [Theory]
    [InlineData("Employee")]
    [InlineData("Customer")]
    public async Task Assign_AsNonAdmin_Returns403AndChangesNothing(string role)
    {
        var employee = await CreateEmployeeAsync();
        var newBranchId = await m_database.CreateBranchAsync();
        var token = role == "Employee" ? employee.Token : await CreateTokenAsync(role);

        var response = await PutBranchAsync(token, employee.AccountId, newBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        await AssertBranchUnchangedAsync(employee.Token);
    }

    // EBR-08
    [Fact]
    public async Task Assign_TamperedToken_Returns401()
    {
        var employee = await CreateEmployeeAsync();
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(Tamper(employee.AdminToken), employee.AccountId, newBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Unauthorized, 401, "auth");
        await AssertBranchUnchangedAsync(employee.Token);
    }

    // EBR-09 : "Invalid account ID." is mapped to 404 by the global handler
    [Fact]
    public async Task Assign_UnknownAccount_Returns404()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(adminToken, long.MaxValue, newBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 81000, "employee");
    }

    // EBR-10 : the account exists but is a customer
    [Fact]
    public async Task Assign_CustomerAccount_Returns409()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var customer = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(adminToken, customer.AccountId, newBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 81001, "employee");
    }

    // EBR-11 : the Admin created the account but not the profile yet
    [Fact]
    public async Task Assign_WithoutProfile_Returns409()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var account = await CreateEmployeeAccountAsync(adminToken);
        var newBranchId = await m_database.CreateBranchAsync();

        var response = await PutBranchAsync(adminToken, account.AccountId, newBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 81004, "employee");
    }

    // EBR-12 : "Invalid branch ID." is mapped to 404 by the global handler
    [Fact]
    public async Task Assign_UnknownBranch_Returns404()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutBranchAsync(employee.AdminToken, employee.AccountId, "BR99999999");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 81002, "employee");
        await AssertBranchUnchangedAsync(employee.Token);
    }

    // EBR-13 : a transfer to the branch the employee already belongs to is a no-op the procedure rejects
    [Fact]
    public async Task Assign_SameBranch_Returns409()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutBranchAsync(employee.AdminToken, employee.AccountId, SeededBranchId);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 81003, "employee");
        await AssertBranchUnchangedAsync(employee.Token);
    }

    // ---------- 19. PUT /api/employees/{accountId}/branch : invalid data ----------

    // EBR-14 : missing, null, empty and blank branch ids never reach the procedure
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"branchId\":null}")]
    [InlineData("{\"branchId\":\"\"}")]
    [InlineData("{\"branchId\":\"   \"}")]
    public async Task Assign_MissingOrBlankBranch_Returns400AndChangesNothing(string json)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutRawAsync(employee.AdminToken, employee.AccountId, json);

        await AssertValidationErrorAsync(response);
        await AssertBranchUnchangedAsync(employee.Token);
    }

    // EBR-15 : one character over the NCHAR(10) of the procedure parameter
    [Fact]
    public async Task Assign_BranchTooLong_Returns400AndChangesNothing()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutBranchAsync(employee.AdminToken, employee.AccountId, new string('B', 11));

        await AssertValidationErrorAsync(response);
        await AssertBranchUnchangedAsync(employee.Token);
    }

    // EBR-16
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("not json")]
    public async Task Assign_UnreadableBody_Returns400(string json)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutRawAsync(employee.AdminToken, employee.AccountId, json);

        await AssertValidationErrorAsync(response);
    }
}
