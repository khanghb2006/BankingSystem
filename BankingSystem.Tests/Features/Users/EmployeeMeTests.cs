using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for GET and PUT /api/employees/me (Task 7), based on docs/tests/users/employee.md sections 7-10
public class EmployeeMeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/admin/employee-accounts";
    private const string EmployeesUrl = "/api/employees";
    private const string MeUrl = "/api/employees/me";
    private const string SeededBranchId = "BR00000001";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public EmployeeMeTests(WebApplicationFactory<Program> factory)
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

    // Precondition of most cases: an employee that already has a profile and is signed in
    private async Task<(string AdminToken, string Token, long AccountId, Dictionary<string, object?> Credentials, Dictionary<string, object?> Body)> CreateEmployeeAsync()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var account = await CreateEmployeeAccountAsync(adminToken);
        var body = NewProfileBody(account.AccountId);

        var created = await SendAsync(HttpMethod.Post, EmployeesUrl, adminToken, JsonContent.Create(body));
        created.EnsureSuccessStatusCode();

        return (adminToken, await LoginAsync(account.Credentials), account.AccountId, account.Credentials, body);
    }

    private Task<HttpResponseMessage> GetMeAsync(string? token)
    {
        return SendAsync(HttpMethod.Get, MeUrl, token);
    }

    private Task<HttpResponseMessage> PutRawAsync(string? token, string json)
    {
        return SendAsync(HttpMethod.Put, MeUrl, token, new StringContent(json, Encoding.UTF8, "application/json"));
    }

    private Task<HttpResponseMessage> PutMeAsync(string? token, Dictionary<string, object?> body)
    {
        return PutRawAsync(token, JsonSerializer.Serialize(body));
    }

    private async Task<JsonDocument> ReadMeAsync(string token)
    {
        var response = await GetMeAsync(token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ApiTestHelpers.ReadBodyAsync(response);
    }

    // Proves a refused request left the profile exactly as the Admin created it
    private async Task AssertUnchangedAsync(string token, long accountId, Dictionary<string, object?> original)
    {
        using var json = await ReadMeAsync(token);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(original["fullName"], data.GetProperty("fullName").GetString());
        Assert.Equal(original["dob"], data.GetProperty("dob").GetString());
        Assert.Equal(original["gender"], data.GetProperty("gender").GetString());
        Assert.Equal(original["address"], await m_database.GetEmployeeAddressAsync(accountId));
    }

    private static Task AssertValidationErrorAsync(HttpResponseMessage response)
    {
        return ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    // ---------- 7. GET /api/employees/me ----------

    // EPF-01 : the whole profile of the token owner, shaped as vw_EmployeeDetails
    [Fact]
    public async Task Get_WithProfile_ReturnsOwnProfile()
    {
        var employee = await CreateEmployeeAsync();

        using var json = await ReadMeAsync(employee.Token);
        var data = json.RootElement.GetProperty("data");

        var expectedKeys = new[]
        {
            "accountId", "branchId", "createdAt", "dob", "employeeId", "fullName", "gender", "hiredAt",
            "maskedCitizenId", "maskedEmail", "maskedPhone", "position", "status", "updatedAt", "username"
        };
        Assert.Equal(expectedKeys.Order(), data.EnumerateObject().Select(p => p.Name).Order());

        var employeeId = data.GetProperty("employeeId").GetString()!;
        Assert.StartsWith("EMP", employeeId);
        Assert.Equal(employeeId.Trim(), employeeId);

        Assert.Equal(employee.AccountId, data.GetProperty("accountId").GetInt64());
        Assert.Equal(employee.Body["fullName"], data.GetProperty("fullName").GetString());
        Assert.Equal(employee.Body["position"], data.GetProperty("position").GetString());
        Assert.Equal(SeededBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal(employee.Body["dob"], data.GetProperty("dob").GetString());
    }

    // EPF-02 : nothing sensitive in clear text, no offsets in timestamps
    [Fact]
    public async Task Get_WithProfile_MasksSensitiveValuesAndDropsOffsets()
    {
        var employee = await CreateEmployeeAsync();

        var response = await GetMeAsync(employee.Token);
        var text = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain((string)employee.Body["citizenId"]!, text);
        Assert.DoesNotContain((string)employee.Credentials["email"]!, text);
        Assert.DoesNotContain((string)employee.Credentials["phoneNumber"]!, text);

        using var json = JsonDocument.Parse(text);
        var data = json.RootElement.GetProperty("data");

        foreach (var key in new[] { "hiredAt", "createdAt" })
        {
            var value = data.GetProperty(key).GetString()!;
            Assert.DoesNotContain("+", value);
            Assert.False(value.EndsWith('Z'));
        }
    }

    // EPF-03 : the Admin has not created the profile yet
    [Fact]
    public async Task Get_WithoutProfile_Returns404()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var account = await CreateEmployeeAccountAsync(adminToken);
        var token = await LoginAsync(account.Credentials);

        var response = await GetMeAsync(token);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 404, "employee");
    }

    // EPF-04
    [Fact]
    public async Task Get_WithoutToken_Returns401()
    {
        var response = await GetMeAsync(null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // EPF-05 : the Admin sees employees only through the summary list, never through /me
    [Theory]
    [InlineData("Admin")]
    [InlineData("Customer")]
    public async Task Get_AsOtherRole_Returns403(string role)
    {
        var token = await CreateTokenAsync(role);

        var response = await GetMeAsync(token);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
    }

    // EPF-06 : the account comes from the token, so two employees never see each other
    [Fact]
    public async Task Get_TwoEmployees_EachSeesOnlyOwnProfile()
    {
        var first = await CreateEmployeeAsync();
        var second = await CreateEmployeeAsync();

        using var firstJson = await ReadMeAsync(first.Token);
        using var secondJson = await ReadMeAsync(second.Token);

        Assert.Equal(first.AccountId, firstJson.RootElement.GetProperty("data").GetProperty("accountId").GetInt64());
        Assert.Equal(second.AccountId, secondJson.RootElement.GetProperty("data").GetProperty("accountId").GetInt64());
        Assert.NotEqual(first.AccountId, second.AccountId);
    }

    // EPF-07 : a character in the middle of the signature always carries real bits
    [Fact]
    public async Task Get_TamperedToken_Returns401()
    {
        var employee = await CreateEmployeeAsync();

        var response = await GetMeAsync(Tamper(employee.Token));

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Unauthorized, 401, "auth");
    }

    private static string Tamper(string token)
    {
        var characters = token.ToCharArray();
        var position = token.LastIndexOf('.') + 10;
        characters[position] = characters[position] == 'A' ? 'B' : 'A';

        return new string(characters);
    }

    // ---------- 8. PUT /api/employees/me : accepted ----------

    // EUP-01 : only the sent field changes
    [Fact]
    public async Task Update_OnlyFullName_ChangesOnlyFullName()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutMeAsync(employee.Token, new() { ["fullName"] = "Nguyen Van Moi" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal("Nguyen Van Moi", data.GetProperty("fullName").GetString());
        Assert.Equal(employee.Body["dob"], data.GetProperty("dob").GetString());
        Assert.Equal(employee.Body["gender"], data.GetProperty("gender").GetString());
        Assert.Equal(employee.Body["position"], data.GetProperty("position").GetString());
        Assert.Equal(SeededBranchId, data.GetProperty("branchId").GetString());
        Assert.NotEqual(JsonValueKind.Null, data.GetProperty("updatedAt").ValueKind);
    }

    // EUP-02 : the response has no address, so the change is proved through the table
    [Fact]
    public async Task Update_OnlyAddress_ChangesOnlyAddress()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutMeAsync(employee.Token, new() { ["address"] = "99 Le Loi, District 3" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(employee.Body["fullName"], json.RootElement.GetProperty("data").GetProperty("fullName").GetString());
        Assert.Equal("99 Le Loi, District 3", await m_database.GetEmployeeAddressAsync(employee.AccountId));
    }

    // EUP-03 , EUP-04 : every field changes, and a later GET shows the same values
    [Fact]
    public async Task Update_AllFields_ChangesAllFieldsAndGetShowsThem()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutMeAsync(employee.Token, new()
        {
            ["fullName"] = "Le Thi Hoa",
            ["dob"] = "1990-01-15",
            ["gender"] = "Female",
            ["address"] = "1 Hai Ba Trung, District 1"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ReadMeAsync(employee.Token);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal("Le Thi Hoa", data.GetProperty("fullName").GetString());
        Assert.Equal("1990-01-15", data.GetProperty("dob").GetString());
        Assert.Equal("Female", data.GetProperty("gender").GetString());
        Assert.Equal("1 Hai Ba Trung, District 1", await m_database.GetEmployeeAddressAsync(employee.AccountId));
    }

    // EUP-05 : values exactly at the limit are accepted
    [Theory]
    [InlineData("fullName", 100)]
    [InlineData("address", 255)]
    public async Task Update_ValueAtLimit_Returns200(string field, int length)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutMeAsync(employee.Token, new() { [field] = new string('a', length) });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // EUP-05 : the birth date of today is the last accepted one
    [Fact]
    public async Task Update_DateOfBirthToday_Returns200()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutMeAsync(employee.Token, new()
        {
            ["dob"] = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd")
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // EUP-06 : branch, position, status, citizen id and another account id in the body are ignored
    [Fact]
    public async Task Update_BodyCarriesProtectedFields_IgnoresThem()
    {
        var employee = await CreateEmployeeAsync();
        var other = await CreateEmployeeAsync();

        var response = await PutMeAsync(employee.Token, new()
        {
            ["fullName"] = "Pham Van Moi",
            ["branchId"] = "BR99999999",
            ["position"] = "Manager",
            ["status"] = "Resigned",
            ["citizenId"] = RandomDigits(12),
            ["accountId"] = other.AccountId
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(employee.AccountId, data.GetProperty("accountId").GetInt64());
        Assert.Equal(SeededBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal("Teller", data.GetProperty("position").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());

        // The other employee was never touched
        await AssertUnchangedAsync(other.Token, other.AccountId, other.Body);
    }

    // ---------- 9. PUT /api/employees/me : refused ----------

    // EUP-07 : nothing to change is a conflict reported by the procedure
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"fullName\":null,\"dob\":null,\"gender\":null,\"address\":null}")]
    public async Task Update_NothingToChange_Returns409(string json)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutRawAsync(employee.Token, json);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 86002, "employee");
        await AssertUnchangedAsync(employee.Token, employee.AccountId, employee.Body);
    }

    // EUP-08 : the procedure reports a failed update when no profile row exists
    [Fact]
    public async Task Update_WithoutProfile_Returns409()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var account = await CreateEmployeeAccountAsync(adminToken);
        var token = await LoginAsync(account.Credentials);

        var response = await PutMeAsync(token, new() { ["fullName"] = "Nguyen Van Moi" });

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 86003, "employee");
    }

    // EUP-09
    [Fact]
    public async Task Update_WithoutToken_Returns401()
    {
        var response = await PutMeAsync(null, new() { ["fullName"] = "Nguyen Van Moi" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // EUP-10 : neither the Admin nor a customer may edit an employee profile through /me
    [Theory]
    [InlineData("Admin")]
    [InlineData("Customer")]
    public async Task Update_AsOtherRole_Returns403AndChangesNothing(string role)
    {
        var employee = await CreateEmployeeAsync();
        var token = await CreateTokenAsync(role);

        var response = await PutMeAsync(token, new() { ["fullName"] = "Nguyen Van Moi" });

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        await AssertUnchangedAsync(employee.Token, employee.AccountId, employee.Body);
    }

    // EUP-11
    [Fact]
    public async Task Update_TamperedToken_Returns401()
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutMeAsync(Tamper(employee.Token), new() { ["fullName"] = "Nguyen Van Moi" });

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Unauthorized, 401, "auth");
        await AssertUnchangedAsync(employee.Token, employee.AccountId, employee.Body);
    }

    // ---------- 10. PUT /api/employees/me : invalid data ----------

    // EUP-12 , EUP-13 , EUP-14 : every refused body leaves the profile as the Admin created it
    [Theory]
    [InlineData("fullName", "")]
    [InlineData("fullName", "TOO_LONG_100")]
    [InlineData("address", "")]
    [InlineData("address", "TOO_LONG_255")]
    [InlineData("gender", "male")]
    [InlineData("gender", "Unknown")]
    [InlineData("dob", "TOMORROW")]
    [InlineData("dob", "25/12/2000")]
    public async Task Update_InvalidField_Returns400AndChangesNothing(string field, string value)
    {
        var employee = await CreateEmployeeAsync();

        var sent = value switch
        {
            "TOO_LONG_100" => new string('a', 101),
            "TOO_LONG_255" => new string('a', 256),
            "TOMORROW" => DateOnly.FromDateTime(DateTime.Today.AddDays(1)).ToString("yyyy-MM-dd"),
            _ => value
        };

        var response = await PutMeAsync(employee.Token, new() { [field] = sent });

        await AssertValidationErrorAsync(response);
        await AssertUnchangedAsync(employee.Token, employee.AccountId, employee.Body);
    }

    // EUP-15
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("not json")]
    public async Task Update_UnreadableBody_Returns400(string json)
    {
        var employee = await CreateEmployeeAsync();

        var response = await PutRawAsync(employee.Token, json);

        await AssertValidationErrorAsync(response);
    }
}
