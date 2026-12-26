using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for the customer profile endpoints (Task 6), based on docs/tests/users/customer.md
public class UserTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string CustomersUrl = "/api/customers";
    private const string MyProfileUrl = "/api/customers/me";
    private const string SeededBranchId = "BR00000001";

    // Marks a field that must be left out of the body instead of being sent empty
    private const string Missing = "<missing>";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public UserTests(WebApplicationFactory<Program> factory)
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


    // CUS-01 , CUS-02 : the whole profile comes back, with every sensitive value masked
    [Fact]
    public async Task Create_ValidRequest_ReturnsMaskedProfile()
    {
        var account = await CreateCustomerAccountAsync();
        var body = NewProfileBody();

        var response = await CreateProfileAsync(account.Token, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var text = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(text);
        var data = json.RootElement.GetProperty("data");

        // An exact list of keys also proves the raw citizen id, email and phone are not returned
        Assert.Equal(
            new[]
            {
                "customerId", "accountId", "username", "maskedEmail", "maskedPhoneNumber", "fullName",
                "dob", "gender", "maskedCitizenId", "address", "branchId", "createdAt", "updatedAt"
            },
            data.EnumerateObject().Select(p => p.Name));

        var customerId = data.GetProperty("customerId").GetString()!;
        Assert.StartsWith("CIF", customerId);
        Assert.Equal(customerId.Trim(), customerId);

        Assert.Equal(account.AccountId, data.GetProperty("accountId").GetInt64());
        Assert.Equal(SeededBranchId, data.GetProperty("branchId").GetString());
        Assert.Equal("1990-05-17", data.GetProperty("dob").GetString());

        var citizenId = (string)body["citizenId"]!;
        var maskedCitizenId = data.GetProperty("maskedCitizenId").GetString()!;
        Assert.NotEqual(citizenId, maskedCitizenId);
        Assert.Contains("*", maskedCitizenId);
        Assert.DoesNotContain(citizenId, text);

        // Timestamps are ISO-8601 without an offset. updatedAt is set already because the column defaults to now
        Assert.DoesNotContain("+", data.GetProperty("createdAt").GetString()!);
        Assert.DoesNotContain("+", data.GetProperty("updatedAt").GetString()!);

        Assert.Equal(1, await m_database.CountCustomerProfilesAsync(account.AccountId));
    }


    // CUS-03 : today is the last accepted birth date (CUS-15 is the first refused one)
    [Fact]
    public async Task Create_DateOfBirthToday_Returns200()
    {
        var account = await CreateCustomerAccountAsync();
        var body = NewProfileBody();
        body["dob"] = DateTime.Today.ToString("yyyy-MM-dd");

        var response = await CreateProfileAsync(account.Token, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    // CUS-04 : the longest accepted value of each limited field, and the shortest citizen id
    [Theory]
    [InlineData("fullName", 100)]
    [InlineData("address", 255)]
    [InlineData("citizenId", 9)]
    [InlineData("citizenId", 20)]
    public async Task Create_ValueAtLimit_Returns200(string field, int length)
    {
        var account = await CreateCustomerAccountAsync();
        var body = NewProfileBody();
        body[field] = field == "citizenId" ? RandomDigits(length) : new string('a', length);

        var response = await CreateProfileAsync(account.Token, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    // CUS-05 : one profile per account
    [Fact]
    public async Task Create_SecondTime_Returns409()
    {
        var account = await CreateCustomerAccountAsync();

        Assert.Equal(HttpStatusCode.OK, (await CreateProfileAsync(account.Token, NewProfileBody())).StatusCode);

        var second = await CreateProfileAsync(account.Token, NewProfileBody());

        await ApiTestHelpers.AssertErrorAsync(second, HttpStatusCode.Conflict, 72003, "customer");
        Assert.Equal(1, await m_database.CountCustomerProfilesAsync(account.AccountId));
    }


    // CUS-06 : the citizen id identifies one person, so a second account cannot reuse it
    [Fact]
    public async Task Create_DuplicateCitizenId_Returns409()
    {
        var first = await CreateCustomerAccountAsync();
        var second = await CreateCustomerAccountAsync();
        var body = NewProfileBody();

        Assert.Equal(HttpStatusCode.OK, (await CreateProfileAsync(first.Token, body)).StatusCode);

        var response = await CreateProfileAsync(second.Token, body);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 72005, "customer");
        Assert.Equal(0, await m_database.CountCustomerProfilesAsync(second.AccountId));
    }


    // CUS-07
    [Fact]
    public async Task Create_UnknownBranch_Returns404()
    {
        var account = await CreateCustomerAccountAsync();
        var body = NewProfileBody();
        body["branchId"] = "BR99999999";

        var response = await CreateProfileAsync(account.Token, body);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 72004, "customer");
        Assert.Equal(0, await m_database.CountCustomerProfilesAsync(account.AccountId));
    }


    // CUS-08 : the token outlives the status, so the procedure is the one that refuses
    [Fact]
    public async Task Create_AccountLockedAfterLogin_Returns409()
    {
        var account = await CreateCustomerAccountAsync();
        await m_database.SetAccountStatusAsync(account.AccountId, "Locked");

        var response = await CreateProfileAsync(account.Token, NewProfileBody());

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, 72002, "customer");
        Assert.Equal(0, await m_database.CountCustomerProfilesAsync(account.AccountId));
    }


    // CUS-09
    [Fact]
    public async Task Create_WithoutToken_Returns401()
    {
        var response = await CreateProfileAsync(null, NewProfileBody());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    // CUS-10 : only customers own a customer profile, staff are refused with the standard envelope
    [Fact]
    public async Task Create_AsEmployee_Returns403()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        await m_database.SetAccountRoleAsync(account.AccountId, "Employee");

        // The role travels inside the token, so sign in after the change
        var token = await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);

        var response = await CreateProfileAsync(token, NewProfileBody());

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        Assert.Equal(0, await m_database.CountCustomerProfilesAsync(account.AccountId));
    }


    // CUS-11 : the account always comes from the token, never from the body
    [Fact]
    public async Task Create_BodyCarriesOtherAccountId_ProfileBelongsToTokenOwner()
    {
        var owner = await CreateCustomerAccountAsync();
        var other = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        var body = NewProfileBody();
        body["accountId"] = other.AccountId;

        var response = await CreateProfileAsync(owner.Token, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(owner.AccountId, json.RootElement.GetProperty("data").GetProperty("accountId").GetInt64());

        Assert.Equal(1, await m_database.CountCustomerProfilesAsync(owner.AccountId));
        Assert.Equal(0, await m_database.CountCustomerProfilesAsync(other.AccountId));
    }


    // CUS-12 , CUS-13 , CUS-14 , CUS-16 , CUS-18
    [Theory]
    [InlineData("fullName", Missing)]
    [InlineData("fullName", "")]
    [InlineData("fullName", "   ")]
    [InlineData("dob", Missing)]
    [InlineData("dob", "not-a-date")]
    [InlineData("dob", "1990-02-30")]
    [InlineData("gender", Missing)]
    [InlineData("gender", "Robot")]
    [InlineData("gender", "male")]
    [InlineData("citizenId", Missing)]
    [InlineData("citizenId", "12345678")]
    [InlineData("citizenId", "123456789012345678901")]
    [InlineData("citizenId", "12345abc9")]
    [InlineData("address", Missing)]
    [InlineData("address", "")]
    [InlineData("branchId", Missing)]
    [InlineData("branchId", "")]
    public async Task Create_InvalidField_Returns400(string field, string value)
    {
        var account = await CreateCustomerAccountAsync();
        var body = NewProfileBody();

        if (value == Missing)
            body.Remove(field);
        else
            body[field] = value;

        var response = await CreateProfileAsync(account.Token, body);

        await AssertValidationErrorAsync(response);
        Assert.Equal(0, await m_database.CountCustomerProfilesAsync(account.AccountId));
    }


    // CUS-15 : the range cannot be written as an attribute, so the service checks it
    [Fact]
    public async Task Create_FutureDateOfBirth_Returns400()
    {
        var account = await CreateCustomerAccountAsync();
        var body = NewProfileBody();
        body["dob"] = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");

        var response = await CreateProfileAsync(account.Token, body);

        await AssertValidationErrorAsync(response);
        Assert.Equal(0, await m_database.CountCustomerProfilesAsync(account.AccountId));
    }


    // CUS-17 : one character over the column size
    [Theory]
    [InlineData("fullName", 101)]
    [InlineData("address", 256)]
    [InlineData("branchId", 11)]
    public async Task Create_ValueTooLong_Returns400(string field, int length)
    {
        var account = await CreateCustomerAccountAsync();
        var body = NewProfileBody();
        body[field] = new string('a', length);

        var response = await CreateProfileAsync(account.Token, body);

        await AssertValidationErrorAsync(response);
        Assert.Equal(0, await m_database.CountCustomerProfilesAsync(account.AccountId));
    }


    // CUS-19 : an empty or broken body is a client error, never a 500
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    public async Task Create_UnreadableBody_Returns400(string json)
    {
        var account = await CreateCustomerAccountAsync();

        var response = await PostRawAsync(account.Token, json);

        await AssertValidationErrorAsync(response);
        Assert.Equal(0, await m_database.CountCustomerProfilesAsync(account.AccountId));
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


    // 6. Search customers : GET /api/customers?citizenId=&fullName=

    private Task<HttpResponseMessage> SearchAsync(string? token, string query)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"{CustomersUrl}?{query}");

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }


    // The role travels inside the token, so the account signs in after its role changed
    private async Task<string> CreateStaffTokenAsync(string role)
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        await m_database.SetAccountRoleAsync(account.AccountId, role);

        return await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);
    }


    // A customer whose name holds a random marker, so a search finds only this customer.
    // A caller may pass its own marker to give several customers a shared prefix
    private async Task<(string CustomerId, string CitizenId, string Marker)> CreateSearchableCustomerAsync(string? marker = null)
    {
        var account = await CreateCustomerAccountAsync();
        marker ??= Guid.NewGuid().ToString("N")[..10];
        var body = NewProfileBody();
        body["fullName"] = $"Nguyen {marker}";

        var response = await CreateProfileAsync(account.Token, body);
        response.EnsureSuccessStatusCode();

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var customerId = json.RootElement.GetProperty("data").GetProperty("customerId").GetString()!;

        return (customerId, (string)body["citizenId"]!, marker);
    }


    // SRC-01 : the citizen id is matched exactly
    [Fact]
    public async Task Search_ByCitizenId_ReturnsThatCustomer()
    {
        var customer = await CreateSearchableCustomerAsync();
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, $"citizenId={customer.CitizenId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(1, data.GetArrayLength());
        Assert.Equal(customer.CustomerId, data[0].GetProperty("customerId").GetString());
    }


    // SRC-02 : a part of the name is enough
    [Fact]
    public async Task Search_ByPartOfFullName_ReturnsThatCustomer()
    {
        var customer = await CreateSearchableCustomerAsync();
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, $"fullName={customer.Marker}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(1, data.GetArrayLength());
        Assert.Equal(customer.CustomerId, data[0].GetProperty("customerId").GetString());
    }


    // SRC-03 : nobody matches is a normal answer, not an error
    [Fact]
    public async Task Search_NoMatch_ReturnsEmptyList()
    {
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, $"fullName=NoSuch{Guid.NewGuid():N}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(0, json.RootElement.GetProperty("data").GetArrayLength());
    }


    // SRC-04 : the service refuses it before the proc would answer 409
    [Fact]
    public async Task Search_WithoutCriteria_Returns400()
    {
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, "");

        await AssertValidationErrorAsync(response);
    }


    // SRC-05 : lookup is a staff tool, customers are refused with the standard envelope
    [Fact]
    public async Task Search_AsCustomer_Returns403()
    {
        var customer = await CreateCustomerAccountAsync();

        var response = await SearchAsync(customer.Token, "fullName=Nguyen");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
    }


    // SRC-06
    [Fact]
    public async Task Search_WithoutToken_Returns401()
    {
        var response = await SearchAsync(null, "fullName=Nguyen");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    // SRC-07
    [Fact]
    public async Task Search_AsAdmin_Returns200()
    {
        var adminToken = await CreateStaffTokenAsync("Admin");

        var response = await SearchAsync(adminToken, $"fullName=NoSuch{Guid.NewGuid():N}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    // SRC-08 : an exact list of keys also proves the raw citizen id, email and phone are not returned
    [Fact]
    public async Task Search_Result_HasOnlyMaskedSummaryFields()
    {
        var customer = await CreateSearchableCustomerAsync();
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, $"citizenId={customer.CitizenId}");
        var text = await response.Content.ReadAsStringAsync();

        using var json = JsonDocument.Parse(text);
        var item = json.RootElement.GetProperty("data")[0];

        Assert.Equal(
            new[] { "customerId", "fullName", "maskedEmail", "maskedPhoneNumber", "branchId", "createdAt", "status" },
            item.EnumerateObject().Select(p => p.Name));

        Assert.Equal(item.GetProperty("customerId").GetString()!.Trim(), item.GetProperty("customerId").GetString());
        Assert.DoesNotContain(customer.CitizenId, text);
    }


    private static int TotalCount(HttpResponseMessage response)
    {
        return int.Parse(response.Headers.GetValues("X-Total-Count").Single());
    }


    // SRC-09 : known limit, the proc does not escape LIKE wildcards, so "%" matches everyone
    [Fact]
    public async Task Search_PercentSign_MatchesEveryCustomer()
    {
        await CreateSearchableCustomerAsync();
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, "fullName=%25");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // The seed already holds customers, so "everyone" is more than the one just created
        Assert.True(TotalCount(response) > 1);
    }


    // SRC-10 : the citizen id is an exact match, a prefix finds nobody
    [Fact]
    public async Task Search_PartOfCitizenId_ReturnsEmptyList()
    {
        var customer = await CreateSearchableCustomerAsync();
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, $"citizenId={customer.CitizenId[..5]}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(0, json.RootElement.GetProperty("data").GetArrayLength());
    }


    // SRC-11 : both criteria must hold at once
    [Fact]
    public async Task Search_BothCriteria_AreCombinedWithAnd()
    {
        var first = await CreateSearchableCustomerAsync();
        var second = await CreateSearchableCustomerAsync();
        var staffToken = await CreateStaffTokenAsync("Employee");

        var sameCustomer = await SearchAsync(staffToken, $"citizenId={first.CitizenId}&fullName={first.Marker}");
        var mixedCustomers = await SearchAsync(staffToken, $"citizenId={first.CitizenId}&fullName={second.Marker}");

        Assert.Equal(1, TotalCount(sameCustomer));
        Assert.Equal(0, TotalCount(mixedCustomers));
    }


    // SRC-12 : the stored marker is lower case, the search sends it in upper case
    [Fact]
    public async Task Search_FullNameInDifferentCase_StillMatches()
    {
        var customer = await CreateSearchableCustomerAsync();
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, $"fullName={customer.Marker.ToUpperInvariant()}");

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(1, data.GetArrayLength());
        Assert.Equal(customer.CustomerId, data[0].GetProperty("customerId").GetString());
    }


    // SRC-13 : a blank value counts as not sent, otherwise "" would match every customer
    [Theory]
    [InlineData("fullName=")]
    [InlineData("fullName=%20%20%20")]
    [InlineData("citizenId=&fullName=%20")]
    public async Task Search_BlankCriteria_Returns400(string query)
    {
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, query);

        await AssertValidationErrorAsync(response);
    }


    // SRC-14 : the total counts every match while data holds one page
    [Fact]
    public async Task Search_WithPaging_ReturnsPagesAndTotalCount()
    {
        var prefix = Guid.NewGuid().ToString("N")[..8];

        for (var i = 0; i < 3; i++)
            await CreateSearchableCustomerAsync($"{prefix}{i}");

        var staffToken = await CreateStaffTokenAsync("Employee");

        var expectedPageSizes = new[] { 2, 1, 0 };

        for (var page = 0; page < expectedPageSizes.Length; page++)
        {
            var response = await SearchAsync(staffToken, $"fullName={prefix}&size=2&page={page}");

            Assert.Equal(3, TotalCount(response));

            using var json = await ApiTestHelpers.ReadBodyAsync(response);
            Assert.Equal(expectedPageSizes[page], json.RootElement.GetProperty("data").GetArrayLength());
        }
    }


    // SRC-15 : the proc sorts by name, so the order does not depend on who was created first
    [Fact]
    public async Task Search_Results_AreSortedByFullName()
    {
        var prefix = Guid.NewGuid().ToString("N")[..8];
        var created = new Dictionary<string, string>();

        // Created in reverse order on purpose
        foreach (var suffix in new[] { "c", "b", "a" })
            created[suffix] = (await CreateSearchableCustomerAsync($"{prefix}{suffix}")).CustomerId;

        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await SearchAsync(staffToken, $"fullName={prefix}");

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var ids = json.RootElement.GetProperty("data").EnumerateArray()
            .Select(item => item.GetProperty("customerId").GetString());

        Assert.Equal(new[] { created["a"], created["b"], created["c"] }, ids);
    }


    // 7. Customer overview : GET /api/customers/{customerId}/summary

    private Task<HttpResponseMessage> GetOverviewAsync(string? token, string customerId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"{CustomersUrl}/{customerId}/summary");

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }


    // SUM-01 : a new customer has no banking account and no card yet
    [Fact]
    public async Task Overview_NewCustomer_ReturnsZeroCounts()
    {
        var customer = await CreateSearchableCustomerAsync();
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await GetOverviewAsync(staffToken, customer.CustomerId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal(
            new[] { "customerId", "fullName", "maskedEmail", "maskedPhoneNumber", "numberOfBankingAccounts", "numberOfCards" },
            data.EnumerateObject().Select(p => p.Name));

        Assert.Equal(customer.CustomerId, data.GetProperty("customerId").GetString());
        Assert.Equal(0, data.GetProperty("numberOfBankingAccounts").GetInt32());
        Assert.Equal(0, data.GetProperty("numberOfCards").GetInt32());
    }


    // SUM-02 : the proc throws 74000 and the handler turns the word "Invalid" into 404
    [Fact]
    public async Task Overview_UnknownCustomer_Returns404()
    {
        var staffToken = await CreateStaffTokenAsync("Employee");

        var response = await GetOverviewAsync(staffToken, "CIF9999999");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.NotFound, 74000, "customer");
    }


    // SUM-03 : the overview is a staff view, even a customer's own id is refused
    [Fact]
    public async Task Overview_AsCustomer_Returns403()
    {
        var self = await CreateCustomerWithProfileAsync();
        using var profile = await ReadMyProfileAsync(self.Token);
        var ownId = profile.RootElement.GetProperty("data").GetProperty("customerId").GetString()!;
        var otherId = (await CreateSearchableCustomerAsync()).CustomerId;

        foreach (var customerId in new[] { ownId, otherId })
        {
            var response = await GetOverviewAsync(self.Token, customerId);

            await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Forbidden, 403, "auth");
        }
    }


    // SUM-04
    [Fact]
    public async Task Overview_WithoutToken_Returns401()
    {
        var customer = await CreateSearchableCustomerAsync();

        var response = await GetOverviewAsync(null, customer.CustomerId);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    // SUM-05 : the raw email and phone come from the database, so they are compared with what is stored
    [Fact]
    public async Task Overview_Response_DoesNotContainRawEmailOrPhone()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        var token = await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);

        var created = await CreateProfileAsync(token, NewProfileBody());
        created.EnsureSuccessStatusCode();

        using var createdJson = await ApiTestHelpers.ReadBodyAsync(created);
        var customerId = createdJson.RootElement.GetProperty("data").GetProperty("customerId").GetString()!;

        var staffToken = await CreateStaffTokenAsync("Employee");
        var response = await GetOverviewAsync(staffToken, customerId);
        var text = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain($"{account.Username}@example.com", text);
        Assert.DoesNotContain(await m_database.GetPhoneNumberAsync(account.AccountId), text);
    }
}
