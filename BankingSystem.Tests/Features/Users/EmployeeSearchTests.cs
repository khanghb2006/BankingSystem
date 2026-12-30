using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for GET /api/employees (Task 7, spec users/12), based on docs/tests/users/employee.md sections 20-22
public class EmployeeSearchTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AccountsUrl = "/api/admin/employee-accounts";
    private const string EmployeesUrl = "/api/employees";
    private const string SeededBranchId = "BR00000001";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public EmployeeSearchTests(WebApplicationFactory<Program> factory)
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

    // The database keeps data between runs, so a random word is what makes a name searchable on its own
    private static string NewSearchWord()
    {
        return "Srch" + Guid.NewGuid().ToString("N")[..12];
    }

    // A searchable employee made through the real two step flow
    private async Task<(string FullName, string CitizenId, Dictionary<string, object?> Credentials)> CreateEmployeeAsync(
        string adminToken, string fullName)
    {
        var credentials = ApiTestHelpers.NewRegisterBody();

        var account = await SendAsync(HttpMethod.Post, AccountsUrl, adminToken, JsonContent.Create(credentials));
        account.EnsureSuccessStatusCode();

        using var accountJson = await ApiTestHelpers.ReadBodyAsync(account);
        var accountId = accountJson.RootElement.GetProperty("data").GetProperty("accountId").GetInt64();

        var citizenId = RandomDigits(12);

        var profile = await SendAsync(HttpMethod.Post, EmployeesUrl, adminToken, JsonContent.Create(new Dictionary<string, object?>
        {
            ["accountId"] = accountId,
            ["branchId"] = SeededBranchId,
            ["fullName"] = fullName,
            ["dob"] = "1995-05-20",
            ["gender"] = "Male",
            ["citizenId"] = citizenId,
            ["address"] = "12 Nguyen Hue, District 1",
            ["position"] = "Teller"
        }));
        profile.EnsureSuccessStatusCode();

        return (fullName, citizenId, credentials);
    }

    private Task<HttpResponseMessage> SearchAsync(string? token, string query)
    {
        return SendAsync(HttpMethod.Get, $"{EmployeesUrl}?{query}", token);
    }

    private static int TotalCount(HttpResponseMessage response)
    {
        return int.Parse(response.Headers.GetValues("X-Total-Count").Single());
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

    // ---------- 20. GET /api/employees : accepted ----------

    // ESR-01 : one match, shaped as vw_EmployeeSummary
    [Fact]
    public async Task Search_ByFullName_ReturnsSummaryOfThatEmployee()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var word = NewSearchWord();
        var employee = await CreateEmployeeAsync(adminToken, word + " Nhan Vien");

        var response = await SearchAsync(adminToken, $"fullName={word}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(1, data.GetArrayLength());

        var item = data[0];
        var expectedKeys = new[]
        {
            "branchId", "employeeId", "fullName", "hiredAt", "maskedCitizenId",
            "maskedEmail", "maskedPhone", "position", "status"
        };
        Assert.Equal(expectedKeys.Order(), item.EnumerateObject().Select(p => p.Name).Order());

        var employeeId = item.GetProperty("employeeId").GetString()!;
        Assert.StartsWith("EMP", employeeId);
        Assert.Equal(employeeId.Trim(), employeeId);

        var branchId = item.GetProperty("branchId").GetString()!;
        Assert.Equal(branchId.Trim(), branchId);

        Assert.Equal(employee.FullName, item.GetProperty("fullName").GetString());
        Assert.Equal("Teller", item.GetProperty("position").GetString());
    }

    // ESR-02 : the citizen id is matched exactly
    [Fact]
    public async Task Search_ByCitizenId_ReturnsThatEmployeeOnly()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var word = NewSearchWord();
        var employee = await CreateEmployeeAsync(adminToken, word + " Nhan Vien");

        var response = await SearchAsync(adminToken, $"citizenId={employee.CitizenId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(1, data.GetArrayLength());
        Assert.Equal(employee.FullName, data[0].GetProperty("fullName").GetString());
    }

    // ESR-03 : the name is matched as a part of the full name
    [Fact]
    public async Task Search_ByPartOfName_FindsEmployee()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var word = NewSearchWord();
        await CreateEmployeeAsync(adminToken, "Tran " + word + " Van");

        var response = await SearchAsync(adminToken, $"fullName={word}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(1, json.RootElement.GetProperty("data").GetArrayLength());
    }

    // ESR-04 : nothing sensitive in clear text, no offset in the hire date
    [Fact]
    public async Task Search_Result_MasksSensitiveValuesAndDropsOffsets()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var word = NewSearchWord();
        var employee = await CreateEmployeeAsync(adminToken, word + " Nhan Vien");

        var response = await SearchAsync(adminToken, $"fullName={word}");
        var text = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(employee.CitizenId, text);
        Assert.DoesNotContain((string)employee.Credentials["email"]!, text);
        Assert.DoesNotContain((string)employee.Credentials["phoneNumber"]!, text);

        using var json = JsonDocument.Parse(text);
        var item = json.RootElement.GetProperty("data")[0];

        Assert.NotEqual(employee.CitizenId, item.GetProperty("maskedCitizenId").GetString());

        var hiredAt = item.GetProperty("hiredAt").GetString()!;
        Assert.DoesNotContain("+", hiredAt);
        Assert.False(hiredAt.EndsWith('Z'));
    }

    // ESR-05 : both criteria must hold at once
    [Fact]
    public async Task Search_ByBothCriteria_CombinesThemWithAnd()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var wordA = NewSearchWord();
        var wordB = NewSearchWord();
        var first = await CreateEmployeeAsync(adminToken, wordA + " Nhan Vien");
        var second = await CreateEmployeeAsync(adminToken, wordB + " Nhan Vien");

        var sameEmployee = await SearchAsync(adminToken, $"citizenId={first.CitizenId}&fullName={wordA}");
        var differentEmployees = await SearchAsync(adminToken, $"citizenId={first.CitizenId}&fullName={wordB}");

        using var sameJson = await ApiTestHelpers.ReadBodyAsync(sameEmployee);
        using var differentJson = await ApiTestHelpers.ReadBodyAsync(differentEmployees);

        Assert.Equal(1, sameJson.RootElement.GetProperty("data").GetArrayLength());
        Assert.Equal(0, differentJson.RootElement.GetProperty("data").GetArrayLength());
        Assert.NotEqual(first.CitizenId, second.CitizenId);
    }

    // ESR-06 : no match is an empty list, not a 404
    [Fact]
    public async Task Search_NoMatch_ReturnsEmptyListAndZeroTotal()
    {
        var adminToken = await CreateTokenAsync("Admin");

        var response = await SearchAsync(adminToken, $"fullName={NewSearchWord()}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(0, json.RootElement.GetProperty("data").GetArrayLength());
        Assert.Equal(0, TotalCount(response));
    }

    // ESR-07 : the total counts every match while the page holds at most size rows
    [Fact]
    public async Task Search_WithPaging_SlicesResultsAndKeepsTotal()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var word = NewSearchWord();

        for (var i = 0; i < 3; i++)
            await CreateEmployeeAsync(adminToken, $"{word} Nhan Vien {i}");

        var expectedPageSizes = new[] { 2, 1, 0 };

        for (var page = 0; page < expectedPageSizes.Length; page++)
        {
            var response = await SearchAsync(adminToken, $"fullName={word}&page={page}&size=2");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(3, TotalCount(response));

            using var json = await ApiTestHelpers.ReadBodyAsync(response);
            Assert.Equal(expectedPageSizes[page], json.RootElement.GetProperty("data").GetArrayLength());
        }
    }

    // ESR-08 : an empty criterion counts as not provided, the other one still works
    [Fact]
    public async Task Search_EmptyCitizenIdWithName_SearchesByName()
    {
        var adminToken = await CreateTokenAsync("Admin");
        var word = NewSearchWord();
        await CreateEmployeeAsync(adminToken, word + " Nhan Vien");

        var response = await SearchAsync(adminToken, $"citizenId=&fullName={word}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(1, json.RootElement.GetProperty("data").GetArrayLength());
    }

    // ---------- 21. GET /api/employees : refused ----------

    // ESR-09
    [Fact]
    public async Task Search_WithoutToken_Returns401()
    {
        var response = await SearchAsync(null, "fullName=Nguyen");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ESR-10 : only the Admin looks employees up
    [Theory]
    [InlineData("Employee")]
    [InlineData("Customer")]
    public async Task Search_AsNonAdmin_Returns403(string role)
    {
        var token = await CreateTokenAsync(role);

        var response = await SearchAsync(token, "fullName=Nguyen");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
    }

    // ESR-11
    [Fact]
    public async Task Search_TamperedToken_Returns401()
    {
        var adminToken = await CreateTokenAsync("Admin");

        var response = await SearchAsync(Tamper(adminToken), "fullName=Nguyen");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Unauthorized, 401, "auth");
    }

    // ---------- 22. GET /api/employees : invalid data ----------

    // ESR-12 : blank criteria are the same as no criteria
    [Theory]
    [InlineData("")]
    [InlineData("citizenId=&fullName=")]
    [InlineData("citizenId=%20%20&fullName=%20")]
    public async Task Search_WithoutAnyCriterion_Returns400(string query)
    {
        var adminToken = await CreateTokenAsync("Admin");

        var response = await SearchAsync(adminToken, query);

        await AssertValidationErrorAsync(response);
    }

    // ESR-13 : one character over the VARCHAR(20) of the procedure parameter
    [Fact]
    public async Task Search_CitizenIdTooLong_Returns400()
    {
        var adminToken = await CreateTokenAsync("Admin");

        var response = await SearchAsync(adminToken, $"citizenId={new string('1', 21)}");

        await AssertValidationErrorAsync(response);
    }
}
