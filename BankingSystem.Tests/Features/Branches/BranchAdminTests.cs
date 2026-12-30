using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for POST /api/branches (Task 8, spec branches/02), based on docs/tests/branches/branch.md
public class BranchAdminTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string BranchesUrl = "/api/branches";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public BranchAdminTests(WebApplicationFactory<Program> factory)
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

    // Unique so it can be searched for; the "Zz" prefix sorts after the seeded branches
    private static string UniqueName()
    {
        return "Zz BCR " + Guid.NewGuid().ToString("N");
    }

    // A valid body, so each case changes only the field under test
    private static Dictionary<string, object?> NewBranchBody()
    {
        return new Dictionary<string, object?>
        {
            ["branchName"] = UniqueName(),
            ["address"] = "25 Tran Hung Dao, District 5",
            ["phoneNumber"] = "0281234567"
        };
    }

    // Sends the text as is, so missing fields and broken JSON can reach the server
    private Task<HttpResponseMessage> PostRawAsync(string? token, string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, BranchesUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }

    private Task<HttpResponseMessage> PostAsync(string? token, Dictionary<string, object?> body)
    {
        return PostRawAsync(token, JsonSerializer.Serialize(body));
    }

    private async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        return json.RootElement.GetProperty("data").Clone();
    }

    private async Task<JsonElement> CreateBranchAsync(Dictionary<string, object?> body)
    {
        var response = await PostAsync(await CreateTokenAsync("Admin"), body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ReadDataAsync(response);
    }

    // The public list, the same way a guest would look for the branch
    private async Task<JsonElement> SearchByNameAsync(string name)
    {
        var response = await m_client.GetAsync($"{BranchesUrl}?name={Uri.EscapeDataString(name)}");
        response.EnsureSuccessStatusCode();

        return await ReadDataAsync(response);
    }

    private async Task AssertNotCreatedAsync(string name)
    {
        Assert.Equal(0, (await SearchByNameAsync(name)).GetArrayLength());
    }

    private static Task AssertValidationErrorAsync(HttpResponseMessage response)
    {
        return ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    // Changes one field of a valid body and proves the request was refused without writing
    private async Task AssertFieldRejectedAsync(string field, string? value)
    {
        var body = NewBranchBody();
        var name = (string)body["branchName"]!;
        body[field] = value;

        var response = await PostAsync(await CreateTokenAsync("Admin"), body);

        await AssertValidationErrorAsync(response);

        if (field != "branchName")
            await AssertNotCreatedAsync(name);
    }

    private static string Tamper(string token)
    {
        var characters = token.ToCharArray();
        var position = token.LastIndexOf('.') + 10;
        characters[position] = characters[position] == 'A' ? 'B' : 'A';

        return new string(characters);
    }

    // ---------- 1. accepted ----------

    // BCR-01
    [Fact]
    public async Task Create_AsAdmin_Returns201WithActiveBranch()
    {
        var body = NewBranchBody();

        var data = await CreateBranchAsync(body);

        var keys = data.EnumerateObject().Select(property => property.Name).Order();
        Assert.Equal(
            ["address", "branchId", "branchName", "createdAt", "phoneNumber", "status", "updatedAt"], keys);

        var branchId = data.GetProperty("branchId").GetString()!;
        Assert.StartsWith("BR", branchId);
        Assert.Equal(branchId.Trim(), branchId);

        Assert.Equal(body["branchName"], data.GetProperty("branchName").GetString());
        Assert.Equal(body["address"], data.GetProperty("address").GetString());
        Assert.Equal(body["phoneNumber"], data.GetProperty("phoneNumber").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());
        // Both columns default to GETDATE() in the same insert
        Assert.Equal(data.GetProperty("createdAt").GetString(), data.GetProperty("updatedAt").GetString());

        var createdAt = data.GetProperty("createdAt").GetString()!;
        Assert.DoesNotContain("+", createdAt);
        Assert.False(createdAt.EndsWith('Z'));
    }

    // BCR-02 : the new branch is public, no token needed to see it
    [Fact]
    public async Task Create_NewBranch_IsVisibleInPublicListAndDetail()
    {
        var body = NewBranchBody();
        var branchId = (await CreateBranchAsync(body)).GetProperty("branchId").GetString()!;

        var list = await SearchByNameAsync((string)body["branchName"]!);
        var detail = await m_client.GetAsync($"{BranchesUrl}/{branchId}");

        Assert.Equal(branchId, Assert.Single(list.EnumerateArray()).GetProperty("branchId").GetString());
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        Assert.Equal(body["branchName"], (await ReadDataAsync(detail)).GetProperty("branchName").GetString());
    }

    // BCR-03 : the procedure does not enforce unique names
    [Fact]
    public async Task Create_SameBodyTwice_CreatesTwoBranches()
    {
        var body = NewBranchBody();

        var first = await CreateBranchAsync(body);
        var second = await CreateBranchAsync(body);

        Assert.NotEqual(
            first.GetProperty("branchId").GetString(), second.GetProperty("branchId").GetString());
    }

    // BCR-04 : id and status belong to the procedure, never to the client
    [Fact]
    public async Task Create_BodyCarriesIdAndStatus_IgnoresThem()
    {
        var body = NewBranchBody();
        body["branchId"] = "BR99999999";
        body["status"] = "Closed";

        var data = await CreateBranchAsync(body);

        Assert.NotEqual("BR99999999", data.GetProperty("branchId").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());
    }

    // BCR-05 : exactly the lengths the procedure parameters can hold
    [Theory]
    [InlineData(9)]
    [InlineData(20)]
    public async Task Create_ValuesAtLengthLimits_AreStoredInFull(int phoneLength)
    {
        var body = NewBranchBody();
        body["branchName"] = UniqueName().PadRight(100, 'n');
        body["address"] = new string('a', 100);
        body["phoneNumber"] = new string('1', phoneLength);

        var data = await CreateBranchAsync(body);

        Assert.Equal(body["branchName"], data.GetProperty("branchName").GetString());
        Assert.Equal(body["address"], data.GetProperty("address").GetString());
        Assert.Equal(body["phoneNumber"], data.GetProperty("phoneNumber").GetString());
    }

    // BCR-06 : NVARCHAR columns must keep Vietnamese characters
    [Fact]
    public async Task Create_VietnameseText_KeepsAccents()
    {
        var body = NewBranchBody();
        body["branchName"] = UniqueName() + " Chi nhánh Thủ Đức";
        body["address"] = "12 Võ Văn Ngân, phường Linh Chiểu";

        var data = await CreateBranchAsync(body);

        Assert.Equal(body["branchName"], data.GetProperty("branchName").GetString());
        Assert.Equal(body["address"], data.GetProperty("address").GetString());
    }

    // BCR-07
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Create_WithoutValidToken_Returns401AndCreatesNothing(bool tampered)
    {
        var body = NewBranchBody();
        var token = tampered ? Tamper(await CreateTokenAsync("Admin")) : null;

        var response = await PostAsync(token, body);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertNotCreatedAsync((string)body["branchName"]!);
    }

    // BCR-08
    [Theory]
    [InlineData("Customer")]
    [InlineData("Employee")]
    public async Task Create_AsNonAdmin_Returns403AndCreatesNothing(string role)
    {
        var body = NewBranchBody();

        var response = await PostAsync(await CreateTokenAsync(role), body);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        await AssertNotCreatedAsync((string)body["branchName"]!);
    }

    // ---------- 2. invalid data ----------

    // BCR-10 : a null value stands for a missing field
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_MissingOrBlankName_Returns400(string? name)
    {
        await AssertFieldRejectedAsync("branchName", name);
    }

    // BCR-11
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_MissingOrBlankAddress_Returns400(string? address)
    {
        await AssertFieldRejectedAsync("address", address);
    }

    // BCR-12, BCR-13 : empty, too short, too long and non digits
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345678")]
    [InlineData("123456789012345678901")]
    [InlineData("09012abc89")]
    public async Task Create_InvalidPhoneNumber_Returns400(string? phoneNumber)
    {
        await AssertFieldRejectedAsync("phoneNumber", phoneNumber);
    }

    // BCR-14 : SQL Server would silently cut the 101st character
    [Theory]
    [InlineData("branchName")]
    [InlineData("address")]
    public async Task Create_TextTooLong_Returns400(string field)
    {
        await AssertFieldRejectedAsync(field, new string('x', 101));
    }

    // BCR-15
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("not json")]
    public async Task Create_UnreadableBody_Returns400(string json)
    {
        var response = await PostRawAsync(await CreateTokenAsync("Admin"), json);

        await AssertValidationErrorAsync(response);
    }
}
