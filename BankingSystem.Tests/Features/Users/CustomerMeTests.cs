using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for GET and PUT /api/customers/me (Task 6), based on docs/tests/users/customer.md sections 4-5
public class CustomerMeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string CustomersUrl = "/api/customers";
    private const string MyProfileUrl = "/api/customers/me";
    private const string SeededBranchId = "BR00000001";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public CustomerMeTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        var connectionString = factory.Services.GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(connectionString);
    }


    // Precondition of every case: a fresh Active customer account that is already signed in
    private async Task<(long AccountId, string Token)> CreateCustomerAccountAsync()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        var token = await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);

        return (account.AccountId, token);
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
    private static Dictionary<string, object?> NewProfileBody()
    {
        return new Dictionary<string, object?>
        {
            ["fullName"] = "Nguyen Van An",
            ["dob"] = "1990-05-17",
            ["gender"] = "Male",
            ["citizenId"] = RandomDigits(12),
            ["address"] = "12 Le Loi, District 1",
            ["branchId"] = SeededBranchId
        };
    }


    // Sends the text as is, so missing fields and broken JSON can reach the server
    private Task<HttpResponseMessage> PostRawAsync(string? token, string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, CustomersUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }


    private Task<HttpResponseMessage> CreateProfileAsync(string? token, Dictionary<string, object?> body)
    {
        return PostRawAsync(token, JsonSerializer.Serialize(body));
    }


    private Task AssertValidationErrorAsync(HttpResponseMessage response)
    {
        return ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    // 4. View profile : GET /api/customers/me

    private Task<HttpResponseMessage> GetMyProfileAsync(string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, MyProfileUrl);

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }


    // A customer who already created a profile; the body is returned to compare against later
    private async Task<(long AccountId, string Token, Dictionary<string, object?> Body)> CreateCustomerWithProfileAsync()
    {
        var account = await CreateCustomerAccountAsync();
        var body = NewProfileBody();

        (await CreateProfileAsync(account.Token, body)).EnsureSuccessStatusCode();

        return (account.AccountId, account.Token, body);
    }


    // PRF-01 : the stored profile comes back masked, with the same shape as on creation
    [Fact]
    public async Task GetMe_WithProfile_ReturnsMaskedProfile()
    {
        var customer = await CreateCustomerWithProfileAsync();

        var response = await GetMyProfileAsync(customer.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var text = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(text);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(
            new[]
            {
                "customerId", "accountId", "username", "maskedEmail", "maskedPhoneNumber", "fullName",
                "dob", "gender", "maskedCitizenId", "address", "branchId", "createdAt", "updatedAt"
            },
            data.EnumerateObject().Select(p => p.Name));

        Assert.StartsWith("CIF", data.GetProperty("customerId").GetString());
        Assert.Equal(customer.AccountId, data.GetProperty("accountId").GetInt64());
        Assert.Equal(customer.Body["fullName"], data.GetProperty("fullName").GetString());
        Assert.Equal(customer.Body["dob"], data.GetProperty("dob").GetString());
        Assert.Equal(customer.Body["gender"], data.GetProperty("gender").GetString());
        Assert.Equal(customer.Body["address"], data.GetProperty("address").GetString());
        Assert.Equal(customer.Body["branchId"], data.GetProperty("branchId").GetString());

        Assert.DoesNotContain((string)customer.Body["citizenId"]!, text);
    }


    // PRF-02 : a customer who has not created a profile yet is told so, not given an empty answer
    [Fact]
    public async Task GetMe_WithoutProfile_Returns404()
    {
        var account = await CreateCustomerAccountAsync();

        var response = await GetMyProfileAsync(account.Token);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 404, "customer");
    }


    // PRF-03
    [Fact]
    public async Task GetMe_WithoutToken_Returns401()
    {
        var response = await GetMyProfileAsync(null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    // PRF-04
    [Fact]
    public async Task GetMe_AsEmployee_Returns403()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        await m_database.SetAccountRoleAsync(account.AccountId, "Employee");

        var token = await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);

        var response = await GetMyProfileAsync(token);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
    }


    // PRF-05 : the profile always belongs to the token owner, never to someone else
    [Fact]
    public async Task GetMe_TwoCustomers_EachSeesOnlyOwnProfile()
    {
        var first = await CreateCustomerWithProfileAsync();
        var second = await CreateCustomerWithProfileAsync();

        foreach (var customer in new[] { first, second })
        {
            using var json = await ApiTestHelpers.ReadBodyAsync(await GetMyProfileAsync(customer.Token));
            var data = json.RootElement.GetProperty("data");

            Assert.Equal(customer.AccountId, data.GetProperty("accountId").GetInt64());
        }
    }


    // 5. Update profile : PUT /api/customers/me

    private Task<HttpResponseMessage> PutMyProfileAsync(string? token, Dictionary<string, object?> body)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, MyProfileUrl)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }


    // Reads the stored profile through GET, so every case checks what was really saved
    private async Task<JsonDocument> ReadMyProfileAsync(string token)
    {
        var response = await GetMyProfileAsync(token);
        response.EnsureSuccessStatusCode();

        return await ApiTestHelpers.ReadBodyAsync(response);
    }


    // UPD-01 , UPD-03 : only the sent field changes, and the new value is what GET returns afterwards
    [Fact]
    public async Task UpdateMe_OnlyAddress_ChangesOnlyAddress()
    {
        var customer = await CreateCustomerWithProfileAsync();
        using var before = await ReadMyProfileAsync(customer.Token);
        var oldData = before.RootElement.GetProperty("data");

        var response = await PutMyProfileAsync(customer.Token, new() { ["address"] = "99 Hai Ba Trung, District 3" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var after = await ReadMyProfileAsync(customer.Token);
        var newData = after.RootElement.GetProperty("data");

        Assert.Equal("99 Hai Ba Trung, District 3", newData.GetProperty("address").GetString());

        foreach (var field in new[] { "fullName", "dob", "gender", "maskedCitizenId", "branchId", "customerId" })
            Assert.Equal(oldData.GetProperty(field).GetString(), newData.GetProperty(field).GetString());

        // JSON timestamps are cut to whole seconds, so "not older" is the strongest check possible here
        Assert.True(newData.GetProperty("updatedAt").GetDateTime() >= oldData.GetProperty("updatedAt").GetDateTime());
    }


    // UPD-02
    [Fact]
    public async Task UpdateMe_AllFields_ChangesAllFields()
    {
        var customer = await CreateCustomerWithProfileAsync();

        var response = await PutMyProfileAsync(customer.Token, new()
        {
            ["fullName"] = "Tran Thi Binh",
            ["dob"] = "1995-12-01",
            ["gender"] = "Female",
            ["address"] = "5 Nguyen Hue, District 1"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal("Tran Thi Binh", data.GetProperty("fullName").GetString());
        Assert.Equal("1995-12-01", data.GetProperty("dob").GetString());
        Assert.Equal("Female", data.GetProperty("gender").GetString());
        Assert.Equal("5 Nguyen Hue, District 1", data.GetProperty("address").GetString());
    }


    // UPD-04 : the proc rejects an update that has nothing to update
    [Fact]
    public async Task UpdateMe_EmptyBody_Returns409()
    {
        var customer = await CreateCustomerWithProfileAsync();

        var response = await PutMyProfileAsync(customer.Token, new());

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 76004, "customer");
    }


    // UPD-05
    [Fact]
    public async Task UpdateMe_WithoutProfile_Returns404()
    {
        var account = await CreateCustomerAccountAsync();

        var response = await PutMyProfileAsync(account.Token, new() { ["address"] = "Somewhere" });

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 76003, "customer");
    }


    // UPD-06 : identity fields are not part of the update contract, so sending them changes nothing
    [Fact]
    public async Task UpdateMe_IdentityFieldsInBody_AreIgnored()
    {
        var customer = await CreateCustomerWithProfileAsync();
        using var before = await ReadMyProfileAsync(customer.Token);
        var oldData = before.RootElement.GetProperty("data");

        var response = await PutMyProfileAsync(customer.Token, new()
        {
            ["address"] = "New address 1",
            ["citizenId"] = RandomDigits(12),
            ["branchId"] = "BR99999999",
            ["customerId"] = "CIF99999999",
            ["accountId"] = 1
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var after = await ReadMyProfileAsync(customer.Token);
        var newData = after.RootElement.GetProperty("data");

        Assert.Equal(oldData.GetProperty("customerId").GetString(), newData.GetProperty("customerId").GetString());
        Assert.Equal(oldData.GetProperty("branchId").GetString(), newData.GetProperty("branchId").GetString());
        Assert.Equal(oldData.GetProperty("maskedCitizenId").GetString(), newData.GetProperty("maskedCitizenId").GetString());
        Assert.Equal(customer.AccountId, newData.GetProperty("accountId").GetInt64());
    }


    // UPD-07 : each bad value is rejected before the db, and the stored profile stays as it was
    [Fact]
    public async Task UpdateMe_InvalidValues_Return400AndKeepData()
    {
        var customer = await CreateCustomerWithProfileAsync();
        var tomorrow = DateOnly.FromDateTime(DateTime.Today.AddDays(1)).ToString("yyyy-MM-dd");

        var badBodies = new Dictionary<string, object?>[]
        {
            new() { ["gender"] = "Robot" },
            new() { ["fullName"] = "" },
            new() { ["dob"] = tomorrow },
            new() { ["address"] = new string('a', 256) }
        };

        foreach (var body in badBodies)
            await AssertValidationErrorAsync(await PutMyProfileAsync(customer.Token, body));

        using var json = await ReadMyProfileAsync(customer.Token);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(customer.Body["fullName"], data.GetProperty("fullName").GetString());
        Assert.Equal(customer.Body["dob"], data.GetProperty("dob").GetString());
        Assert.Equal(customer.Body["gender"], data.GetProperty("gender").GetString());
        Assert.Equal(customer.Body["address"], data.GetProperty("address").GetString());
    }


    // UPD-08
    [Fact]
    public async Task UpdateMe_WithoutToken_Returns401()
    {
        var response = await PutMyProfileAsync(null, new() { ["address"] = "Somewhere" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    // UPD-09
    [Fact]
    public async Task UpdateMe_AsEmployee_Returns403()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        await m_database.SetAccountRoleAsync(account.AccountId, "Employee");

        var token = await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);

        var response = await PutMyProfileAsync(token, new() { ["address"] = "Somewhere" });

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
    }


    // UPD-10 : an update only ever touches the token owner's profile
    [Fact]
    public async Task UpdateMe_OneCustomer_DoesNotChangeAnother()
    {
        var first = await CreateCustomerWithProfileAsync();
        var second = await CreateCustomerWithProfileAsync();

        (await PutMyProfileAsync(first.Token, new() { ["address"] = "Only the first moved" })).EnsureSuccessStatusCode();

        using var json = await ReadMyProfileAsync(second.Token);

        Assert.Equal(second.Body["address"], json.RootElement.GetProperty("data").GetProperty("address").GetString());
    }
}
