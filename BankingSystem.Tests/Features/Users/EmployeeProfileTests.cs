using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for POST /api/employees (Task 7, step 2), based on docs/tests/users/employee.md sections 4-6
public class EmployeeProfileTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/admin/employee-accounts";
    private const string EmployeesUrl = "/api/employees";
    private const string SeededBranchId = "BR00000001";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public EmployeeProfileTests(WebApplicationFactory<Program> factory)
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

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token, HttpContent? content)
    {
        var request = new HttpRequestMessage(method, url) { Content = content };

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }

    // Step 1 through the real endpoint: an Active Employee account without a profile
    private async Task<(long AccountId, Dictionary<string, object?> Credentials)> CreateEmployeeAccountAsync(string adminToken)
    {
        var credentials = ApiTestHelpers.NewRegisterBody();

        var response = await SendAsync(HttpMethod.Post, AccountsUrl, adminToken, JsonContent.Create(credentials));
        response.EnsureSuccessStatusCode();

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var accountId = json.RootElement.GetProperty("data").GetProperty("accountId").GetInt64();

        return (accountId, credentials);
    }

    // The database keeps data between runs, so a citizen id must never repeat
    private static string RandomDigits(int length)
    {
        var digits = new char[length];

        for (var i = 0; i < length; i++)
            digits[i] = (char)('0' + Random.Shared.Next(10));

        return new string(digits);
    }

    // A valid body, so each case changes only the field under test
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

    private Task<HttpResponseMessage> CreateProfileAsync(string? token, Dictionary<string, object?> body)
    {
        return PostRawAsync(token, JsonSerializer.Serialize(body));
    }

    // Sends the text as is, so broken JSON can reach the server
    private Task<HttpResponseMessage> PostRawAsync(string? token, string json)
    {
        return SendAsync(HttpMethod.Post, EmployeesUrl, token,
            new StringContent(json, Encoding.UTF8, "application/json"));
    }

    // Precondition of most cases: an Admin token plus an Employee account that has no profile yet
    private async Task<(string AdminToken, long AccountId, Dictionary<string, object?> Credentials, Dictionary<string, object?> Body)> PrepareAsync()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var account = await CreateEmployeeAccountAsync(adminToken);

        return (adminToken, account.AccountId, account.Credentials, NewProfileBody(account.AccountId));
    }

    private static Task AssertValidationErrorAsync(HttpResponseMessage response)
    {
        return ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    // Shared by every 400 case: rejected, and nothing was written
    private async Task AssertRejectedAsync(string adminToken, long accountId, Dictionary<string, object?> body)
    {
        var response = await CreateProfileAsync(adminToken, body);

        await AssertValidationErrorAsync(response);
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(accountId));
    }

    // ---------- 9. success ----------

    // EMP-01 : the whole profile comes back, shaped as vw_EmployeeDetails
    [Fact]
    public async Task Create_AsAdmin_ReturnsFullProfile()
    {
        var setup = await PrepareAsync();

        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.True(json.RootElement.GetProperty("success").GetBoolean());

        var data = json.RootElement.GetProperty("data");

        var expectedKeys = new[]
        {
            "accountId", "branchId", "createdAt", "dob", "employeeId", "fullName", "gender",
            "hiredAt", "maskedCitizenId", "maskedEmail", "maskedPhone", "position", "status", "updatedAt",
            "username"
        };
        Assert.Equal(expectedKeys.Order(), data.EnumerateObject().Select(p => p.Name).Order());

        var employeeId = data.GetProperty("employeeId").GetString()!;
        Assert.StartsWith("EMP", employeeId);
        Assert.Equal(employeeId.Trim(), employeeId);

        Assert.Equal(setup.AccountId, data.GetProperty("accountId").GetInt64());
        Assert.Equal("Active", data.GetProperty("status").GetString());
        Assert.Equal("Teller", data.GetProperty("position").GetString());
        Assert.Equal(SeededBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal("1995-05-20", data.GetProperty("dob").GetString());

        Assert.Equal(1, await m_database.CountEmployeeProfilesAsync(setup.AccountId));
    }

    // EMP-02 : nothing sensitive leaves the API in clear text
    [Fact]
    public async Task Create_AsAdmin_MasksSensitiveValuesAndDropsOffsets()
    {
        var setup = await PrepareAsync();

        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);
        var text = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain((string)setup.Body["citizenId"]!, text);
        Assert.DoesNotContain((string)setup.Credentials["email"]!, text);
        Assert.DoesNotContain((string)setup.Credentials["phoneNumber"]!, text);

        using var json = JsonDocument.Parse(text);
        var data = json.RootElement.GetProperty("data");

        Assert.NotEqual((string)setup.Body["citizenId"]!, data.GetProperty("maskedCitizenId").GetString());

        foreach (var key in new[] { "hiredAt", "createdAt" })
        {
            var value = data.GetProperty(key).GetString()!;
            Assert.DoesNotContain("+", value);
            Assert.False(value.EndsWith('Z'));
        }
    }

    // EMP-03 : both steps done, the employee signs in with the Employee role
    [Fact]
    public async Task Create_TwoStepFlow_EmployeeCanLogin()
    {
        var setup = await PrepareAsync();

        (await CreateProfileAsync(setup.AdminToken, setup.Body)).EnsureSuccessStatusCode();

        var login = await ApiTestHelpers.LoginAsync(
            m_client, (string)setup.Credentials["username"]!, (string)setup.Credentials["password"]!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(login);
        Assert.Equal("Employee", json.RootElement.GetProperty("data").GetProperty("account").GetProperty("role").GetString());
    }

    // EMP-04
    [Theory]
    [InlineData("Manager")]
    [InlineData("Teller")]
    [InlineData("Loan Officer")]
    [InlineData("Customer Service")]
    public async Task Create_EachPosition_Returns200(string position)
    {
        var setup = await PrepareAsync();
        setup.Body["position"] = position;

        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(position, json.RootElement.GetProperty("data").GetProperty("position").GetString());
    }

    // EMP-05 : values exactly at the limit are accepted
    [Theory]
    [InlineData("citizenId", 9)]
    [InlineData("citizenId", 20)]
    [InlineData("fullName", 100)]
    [InlineData("address", 255)]
    public async Task Create_ValueAtLimit_Returns200(string field, int length)
    {
        var setup = await PrepareAsync();
        setup.Body[field] = field == "citizenId" ? RandomDigits(length) : new string('a', length);

        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // EMP-05 : the birth date of today is the last accepted one
    [Fact]
    public async Task Create_DateOfBirthToday_Returns200()
    {
        var setup = await PrepareAsync();
        setup.Body["dob"] = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd");

        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // EMP-06 : the sequence hands out a new id each time
    [Fact]
    public async Task Create_TwoEmployees_GetDifferentIds()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var ids = new List<string>();

        for (var i = 0; i < 2; i++)
        {
            var account = await CreateEmployeeAccountAsync(adminToken);
            var response = await CreateProfileAsync(adminToken, NewProfileBody(account.AccountId));

            using var json = await ApiTestHelpers.ReadBodyAsync(response);
            ids.Add(json.RootElement.GetProperty("data").GetProperty("employeeId").GetString()!);
        }

        Assert.All(ids, id => Assert.Matches(new Regex(@"^EMP\d{7}$"), id));
        Assert.NotEqual(ids[0], ids[1]);
    }

    // ---------- 10. refused ----------

    // EMP-07
    [Fact]
    public async Task Create_SecondTime_Returns409()
    {
        var setup = await PrepareAsync();
        (await CreateProfileAsync(setup.AdminToken, setup.Body)).EnsureSuccessStatusCode();

        setup.Body["citizenId"] = RandomDigits(12);
        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 82003, "employee");
        Assert.Equal(1, await m_database.CountEmployeeProfilesAsync(setup.AccountId));
    }

    // EMP-08
    [Fact]
    public async Task Create_DuplicateCitizenId_Returns409()
    {
        var first = await PrepareAsync();
        (await CreateProfileAsync(first.AdminToken, first.Body)).EnsureSuccessStatusCode();

        var secondAccount = await CreateEmployeeAccountAsync(first.AdminToken);
        var secondBody = NewProfileBody(secondAccount.AccountId);
        secondBody["citizenId"] = first.Body["citizenId"];

        var response = await CreateProfileAsync(first.AdminToken, secondBody);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 82005, "employee");
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(secondAccount.AccountId));
    }

    // EMP-09
    [Fact]
    public async Task Create_UnknownBranch_Returns404()
    {
        var setup = await PrepareAsync();
        setup.Body["branchId"] = "BR99999999";

        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 82004, "employee");
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(setup.AccountId));
    }

    // EMP-10
    [Fact]
    public async Task Create_UnknownAccount_Returns404()
    {
        var setup = await PrepareAsync();
        setup.Body["accountId"] = 9_000_000_000_000L;

        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 82000, "employee");
    }

    // EMP-11 : a Customer account can never receive an employee profile
    [Fact]
    public async Task Create_AccountIsCustomer_Returns404()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var customer = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);

        var response = await CreateProfileAsync(adminToken, NewProfileBody(customer.AccountId));

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 82001, "employee");
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(customer.AccountId));
    }

    // EMP-12
    [Fact]
    public async Task Create_AccountLocked_Returns404()
    {
        var setup = await PrepareAsync();
        await m_database.SetAccountStatusAsync(setup.AccountId, "Locked");

        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 82002, "employee");
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(setup.AccountId));
    }

    // EMP-13
    [Fact]
    public async Task Create_WithoutToken_Returns401()
    {
        var setup = await PrepareAsync();

        var response = await CreateProfileAsync(null, setup.Body);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(setup.AccountId));
    }

    // EMP-14
    [Fact]
    public async Task Create_AsCustomer_Returns403()
    {
        var setup = await PrepareAsync();
        var customerToken = await CreateTokenAsync("Customer");

        var response = await CreateProfileAsync(customerToken, setup.Body);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(setup.AccountId));
    }

    // EMP-15 : even an employee that already has a profile cannot create another
    [Fact]
    public async Task Create_AsEmployee_Returns403()
    {
        var setup = await PrepareAsync();
        (await CreateProfileAsync(setup.AdminToken, setup.Body)).EnsureSuccessStatusCode();

        var employeeToken = await ApiTestHelpers.LoginForTokenAsync(
            m_client, (string)setup.Credentials["username"]!, (string)setup.Credentials["password"]!);

        var other = await CreateEmployeeAccountAsync(setup.AdminToken);
        var response = await CreateProfileAsync(employeeToken, NewProfileBody(other.AccountId));

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(other.AccountId));
    }

    // EMP-16 : a character in the middle of the signature always carries real bits
    [Fact]
    public async Task Create_TamperedToken_Returns401()
    {
        var setup = await PrepareAsync();

        var characters = setup.AdminToken.ToCharArray();
        var position = setup.AdminToken.LastIndexOf('.') + 10;
        characters[position] = characters[position] == 'A' ? 'B' : 'A';

        var response = await CreateProfileAsync(new string(characters), setup.Body);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Unauthorized, 401, "auth");
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(setup.AccountId));
    }

    // ---------- 11. invalid data ----------

    // EMP-17 : null removes the field, a number sends it as is
    [Theory]
    [InlineData(null)]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task Create_InvalidAccountId_Returns400(long? accountId)
    {
        var setup = await PrepareAsync();

        if (accountId is null)
            setup.Body.Remove("accountId");
        else
            setup.Body["accountId"] = accountId;

        var response = await CreateProfileAsync(setup.AdminToken, setup.Body);

        await AssertValidationErrorAsync(response);
        Assert.Equal(0, await m_database.CountEmployeeProfilesAsync(setup.AccountId));
    }

    // EMP-18 : null removes the field, empty string sends it blank
    [Theory]
    [InlineData("branchId", null)]
    [InlineData("branchId", "")]
    [InlineData("fullName", null)]
    [InlineData("fullName", "")]
    [InlineData("dob", null)]
    [InlineData("dob", "")]
    [InlineData("gender", null)]
    [InlineData("gender", "")]
    [InlineData("citizenId", null)]
    [InlineData("citizenId", "")]
    [InlineData("address", null)]
    [InlineData("address", "")]
    [InlineData("position", null)]
    [InlineData("position", "")]
    public async Task Create_MissingOrBlankField_Returns400(string field, string? value)
    {
        var setup = await PrepareAsync();

        if (value is null)
            setup.Body.Remove(field);
        else
            setup.Body[field] = value;

        await AssertRejectedAsync(setup.AdminToken, setup.AccountId, setup.Body);
    }

    // EMP-19 : one character over the limit
    [Theory]
    [InlineData("branchId", 11)]
    [InlineData("fullName", 101)]
    [InlineData("address", 256)]
    public async Task Create_ValueTooLong_Returns400(string field, int length)
    {
        var setup = await PrepareAsync();
        setup.Body[field] = new string('a', length);

        await AssertRejectedAsync(setup.AdminToken, setup.AccountId, setup.Body);
    }

    // EMP-20 : the allowed values are case sensitive
    [Theory]
    [InlineData("gender", "male")]
    [InlineData("gender", "Unknown")]
    [InlineData("position", "teller")]
    [InlineData("position", "Director")]
    public async Task Create_ValueOutsideList_Returns400(string field, string value)
    {
        var setup = await PrepareAsync();
        setup.Body[field] = value;

        await AssertRejectedAsync(setup.AdminToken, setup.AccountId, setup.Body);
    }

    // EMP-21
    [Theory]
    [InlineData("12345678")]
    [InlineData("123456789012345678901")]
    [InlineData("12345abc6789")]
    public async Task Create_InvalidCitizenId_Returns400(string citizenId)
    {
        var setup = await PrepareAsync();
        setup.Body["citizenId"] = citizenId;

        await AssertRejectedAsync(setup.AdminToken, setup.AccountId, setup.Body);
    }

    // EMP-22 : a future date and a wrong format are both refused
    [Theory]
    [InlineData("future")]
    [InlineData("25/12/2000")]
    public async Task Create_InvalidDateOfBirth_Returns400(string dob)
    {
        var setup = await PrepareAsync();
        setup.Body["dob"] = dob == "future"
            ? DateOnly.FromDateTime(DateTime.Today.AddDays(1)).ToString("yyyy-MM-dd")
            : dob;

        await AssertRejectedAsync(setup.AdminToken, setup.AccountId, setup.Body);
    }

    // EMP-23
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("not json")]
    public async Task Create_UnreadableBody_Returns400(string json)
    {
        var adminToken = await CreateTokenAsync("Admin");

        var response = await PostRawAsync(adminToken, json);

        await AssertValidationErrorAsync(response);
    }
}
