using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for POST /api/admin/employee-accounts, based on docs/tests/users/employee.md
public class AdminEmployeeAccountTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Url = "/api/admin/employee-accounts";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public AdminEmployeeAccountTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        var connectionString = factory.Services.GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(connectionString);
    }

    // The role travels inside the token, so sign in after the role was changed
    private async Task<string> CreateTokenAsync(string role)
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);

        if (role != "Customer")
            await m_database.SetAccountRoleAsync(account.AccountId, role);

        return await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);
    }

    private Task<HttpResponseMessage> PostRawAsync(string? token, string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Url)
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

    // Fresh unique values on every call, the database keeps data between runs
    private static Dictionary<string, object?> NewBody()
    {
        return ApiTestHelpers.NewRegisterBody();
    }

    // Precondition of the rejection cases: an Admin token plus a body that is valid on its own
    private async Task<string> CreateAdminTokenAsync()
    {
        return await CreateTokenAsync("Admin");
    }

    private static Task AssertValidationErrorAsync(HttpResponseMessage response)
    {
        return ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    // ADM-01 : the answer describes an Active Employee and carries nothing about the password
    [Fact]
    public async Task Create_AsAdmin_ReturnsActiveEmployee()
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();

        var response = await PostAsync(token, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.True(json.RootElement.GetProperty("success").GetBoolean());

        var data = json.RootElement.GetProperty("data");
        var keys = data.EnumerateObject().Select(p => p.Name).ToList();

        Assert.Equal("Employee", data.GetProperty("role").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());
        Assert.Equal(body["username"], data.GetProperty("username").GetString());
        Assert.Equal(body["email"], data.GetProperty("email").GetString());
        Assert.Equal(body["phoneNumber"], data.GetProperty("phoneNumber").GetString());
        Assert.Contains("accountId", keys);

        var createdAt = data.GetProperty("createdAt").GetString()!;
        Assert.DoesNotContain("+", createdAt);
        Assert.False(createdAt.EndsWith('Z'));

        Assert.DoesNotContain(keys, key => key.Contains("password", StringComparison.OrdinalIgnoreCase)
            || key.Contains("hash", StringComparison.OrdinalIgnoreCase));
    }

    // ADM-02 : no OTP flow, the new employee signs in at once and the token role is Employee
    [Fact]
    public async Task Create_AsAdmin_NewEmployeeCanLogin()
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();

        await PostAsync(token, body);

        var login = await ApiTestHelpers.LoginAsync(m_client, (string)body["username"]!, (string)body["password"]!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(login);
        var data = json.RootElement.GetProperty("data");

        Assert.False(string.IsNullOrEmpty(data.GetProperty("token").GetString()));
        Assert.Equal("Employee", data.GetProperty("account").GetProperty("role").GetString());
    }

    // ADM-03 : the stored value is a hash, never the plaintext
    [Fact]
    public async Task Create_AsAdmin_StoresHashedPassword()
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();

        var response = await PostAsync(token, body);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var accountId = json.RootElement.GetProperty("data").GetProperty("accountId").GetInt64();

        var stored = await m_database.GetPasswordHashAsync(accountId);

        Assert.False(string.IsNullOrEmpty(stored));
        Assert.NotEqual((string)body["password"]!, stored);
    }

    // ADM-04 : the client can never choose role or status
    [Fact]
    public async Task Create_BodyCarriesRoleAndStatus_StillActiveEmployee()
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();
        body["role"] = "Admin";
        body["status"] = "Pending";

        var response = await PostAsync(token, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = await ApiTestHelpers.ReadBodyAsync(response);
        var data = json.RootElement.GetProperty("data");

        Assert.Equal("Employee", data.GetProperty("role").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());
    }

    // ADM-05 : values exactly at the limit are accepted
    [Fact]
    public async Task Create_UsernameAtLimit_Returns200()
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();
        body["username"] = ("u" + Guid.NewGuid().ToString("N")).PadRight(50, 'x');

        var response = await PostAsync(token, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ADM-05 , ADM-17 : 8 and 128 pass, 7 and 129 do not
    [Theory]
    [InlineData(8, HttpStatusCode.OK)]
    [InlineData(128, HttpStatusCode.OK)]
    [InlineData(7, HttpStatusCode.BadRequest)]
    [InlineData(129, HttpStatusCode.BadRequest)]
    public async Task Create_PasswordLength_RespectsLimit(int length, HttpStatusCode expected)
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();
        body["password"] = new string('p', length);

        var response = await PostAsync(token, body);

        Assert.Equal(expected, response.StatusCode);
    }

    // ADM-06 , ADM-07 , ADM-08 : one value reused, everything else fresh
    [Theory]
    [InlineData("username", 170000)]
    [InlineData("email", 170010)]
    [InlineData("phoneNumber", 170020)]
    public async Task Create_DuplicateField_Returns409(string field, int code)
    {
        var token = await CreateAdminTokenAsync();
        var first = NewBody();
        (await PostAsync(token, first)).EnsureSuccessStatusCode();

        var second = NewBody();
        second[field] = first[field];

        var response = await PostAsync(token, second);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Conflict, code, "admin");
    }

    // ADM-09
    [Fact]
    public async Task Create_WithoutToken_Returns401()
    {
        var response = await PostAsync(null, NewBody());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ADM-10 , ADM-11
    [Theory]
    [InlineData("Customer")]
    [InlineData("Employee")]
    public async Task Create_AsNonAdmin_Returns403(string role)
    {
        var token = await CreateTokenAsync(role);

        var response = await PostAsync(token, NewBody());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ADM-12 : a character in the middle of the signature always carries real bits
    [Fact]
    public async Task Create_TamperedToken_Returns401()
    {
        var token = await CreateAdminTokenAsync();

        var characters = token.ToCharArray();
        var position = token.LastIndexOf('.') + 10;
        characters[position] = characters[position] == 'A' ? 'B' : 'A';

        var response = await PostAsync(new string(characters), NewBody());

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.Unauthorized, 401, "auth");
    }

    // ADM-13 : null removes the field, empty string sends it blank
    [Theory]
    [InlineData("username", null)]
    [InlineData("username", "")]
    [InlineData("email", null)]
    [InlineData("email", "")]
    [InlineData("phoneNumber", null)]
    [InlineData("phoneNumber", "")]
    [InlineData("password", null)]
    [InlineData("password", "")]
    public async Task Create_MissingOrBlankField_Returns400(string field, string? value)
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();

        if (value is null)
            body.Remove(field);
        else
            body[field] = value;

        var response = await PostAsync(token, body);

        await AssertValidationErrorAsync(response);
    }

    // ADM-14 , ADM-15 , ADM-16
    [Theory]
    [InlineData("username", "ab")]
    [InlineData("username", "has space")]
    [InlineData("username", "bad/name")]
    [InlineData("email", "not-an-email")]
    [InlineData("phoneNumber", "12345678")]
    [InlineData("phoneNumber", "12ab34567")]
    public async Task Create_InvalidField_Returns400(string field, string value)
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();
        body[field] = value;

        var response = await PostAsync(token, body);

        await AssertValidationErrorAsync(response);
    }

    // ADM-14 , ADM-15 , ADM-16 : one character over the limit
    [Theory]
    [InlineData("username", 51)]
    [InlineData("email", 101)]
    [InlineData("phoneNumber", 21)]
    public async Task Create_ValueTooLong_Returns400(string field, int length)
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();

        body[field] = field switch
        {
            "email" => new string('e', length - "@x.com".Length) + "@x.com",
            "phoneNumber" => new string('1', length),
            _ => new string('u', length)
        };

        var response = await PostAsync(token, body);

        await AssertValidationErrorAsync(response);
    }

    // ADM-18
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("not json")]
    public async Task Create_UnreadableBody_Returns400(string json)
    {
        var token = await CreateAdminTokenAsync();

        var response = await PostRawAsync(token, json);

        await AssertValidationErrorAsync(response);
    }

    // ADM-19 : a rejected request must not echo the secret it received
    [Fact]
    public async Task Create_InvalidUsername_MessageDoesNotEchoPassword()
    {
        var token = await CreateAdminTokenAsync();
        var body = NewBody();
        body["username"] = "ab";
        body["password"] = "Pl4inSecret-Marker!";

        var response = await PostAsync(token, body);

        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Pl4inSecret-Marker!", text);
    }
}
