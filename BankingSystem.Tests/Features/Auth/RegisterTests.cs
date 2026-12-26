using System.Net;
using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

/*
    Integration tests for POST /api/auth/register base on (docs/tests/auth/register.md)
    Calling the real API against the seeded database
*/
public class RegisterTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string RegisterUrl = "/api/auth/register";
    private const string ValidPassword = "Sup3rSecret!";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public RegisterTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        // Reuse the connection string 
        var connectionString = factory.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string `BankingSystem`");

        this.m_database = new TestDatabase(connectionString);
    }

    // REG-01
    [Fact]
    public async Task Register_ValidRequest_ReturnsPendingCustomer()
    {
        var request = ApiTestHelpers.NewRegisterBody();

        var response = await m_client.PostAsJsonAsync(RegisterUrl, request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        var data = body.RootElement.GetProperty("data");
        Assert.Equal((string)request["username"]! , data.GetProperty("username").GetString());
        Assert.Equal("Pending" , data.GetProperty("status").GetString());
        Assert.Equal("Customer" , data.GetProperty("role").GetString());
        Assert.Equal(JsonValueKind.Number , data.GetProperty("accountId").ValueKind);
    }

    // REG-02 : the stored value must be a real hash not a plaint text
    [Fact]
    public async Task Register_ValidRequest_StoresHashNotPlainPassword()
    {
        var request = ApiTestHelpers.NewRegisterBody();

        var response = await m_client.PostAsJsonAsync(RegisterUrl, request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        var accountId = body.RootElement.GetProperty("data").GetProperty("accountId").GetInt64();

        var storedHash = await m_database.GetPasswordHashAsync(accountId)!;

        Assert.NotEqual(ValidPassword , storedHash);

        // The hashser recognizes its own output, which proves the stored value is a real password
        var hasher = new PasswordHasher<object>();
        var verification = hasher.VerifyHashedPassword((string)request["username"]! , storedHash , ValidPassword);

        Assert.Equal(PasswordVerificationResult.Success , verification);
    }

    //REG-03 : neither the password nor its hash may appear anywhere in the response
    [Fact]
    public async Task Register_ValidRequest_ResponseLeaksNoSecret()
    {
        var request = ApiTestHelpers.NewRegisterBody();
        var response = await m_client.PostAsJsonAsync(RegisterUrl, request);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        var responseText = await response.Content.ReadAsStringAsync();

        using var body = JsonDocument.Parse(responseText);
        var accountId = body.RootElement.GetProperty("data").GetProperty("accountId").GetInt64();
        var storedHash = await m_database.GetPasswordHashAsync(accountId);

        Assert.DoesNotContain(ValidPassword , responseText);
        Assert.DoesNotContain(storedHash , responseText);
        Assert.DoesNotContain("password" , responseText , StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash" , responseText , StringComparison.OrdinalIgnoreCase);
    }

    // REG-05 , REG-06 , REG-07 : duplicate username , email or phone number each exactly one account
    [Theory]
    [InlineData("username" , 140000)]
    [InlineData("email" , 140010)]
    [InlineData("phoneNumber" , 140020)]
    public async Task Register_DuplicateField_ReturnConflict(string field , int expectedCode)
    {
        var existing = ApiTestHelpers.NewRegisterBody();
        (await m_client.PostAsJsonAsync(RegisterUrl , existing))
            .EnsureSuccessStatusCode();

        // Only one field is reused so the conflict cannot from anything else
        var duplicate = ApiTestHelpers.NewRegisterBody();
        duplicate[field] = existing[field];

        var response = await m_client.PostAsJsonAsync(RegisterUrl , duplicate);

        Assert.Equal(HttpStatusCode.Conflict , response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.False(body.RootElement.GetProperty("success").GetBoolean());

        var error = body.RootElement.GetProperty("error");
        Assert.Equal(expectedCode , error.GetProperty("code").GetInt32());
        Assert.Equal("account" , error.GetProperty("domain").GetString());
    }


    // REG-09 : a client can never choose its own role or status 
    [Fact]
    public async Task Register_ExtraPrivilegedFields_AreIgnored()
    {
        var request = ApiTestHelpers.NewRegisterBody();

        request["role"] = "Admin";
        request["status"] = "Active";

        var response = await m_client.PostAsJsonAsync(RegisterUrl , request);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        var data = body.RootElement.GetProperty("data");

        Assert.Equal("Customer" , data.GetProperty("role").GetString());
        Assert.Equal("Pending" , data.GetProperty("status").GetString());
    }


    // REG-10 : every field is madatory
    [Theory]
    [InlineData("username")]
    [InlineData("email")]
    [InlineData("phoneNumber")]
    [InlineData("password")]
    public async Task Register_MissingField_ReturnsBadRequest(string field)
    {
        var request = ApiTestHelpers.NewRegisterBody();
        request.Remove(field);

        var response = await m_client.PostAsJsonAsync(RegisterUrl , request);

        await AssertInvalidAsync(response);
    }


    // REG-11 , REG-11b : password length is accepted from 8 to 12 character only
    [Theory]
    [InlineData(7 , HttpStatusCode.BadRequest)]
    [InlineData(8 , HttpStatusCode.OK)]
    [InlineData(128 , HttpStatusCode.OK)]
    [InlineData(129 , HttpStatusCode.BadRequest)]
    public async Task Register_PasswordLength_RespectsBounds(int lenght , HttpStatusCode expected)
    {
        var request = ApiTestHelpers.NewRegisterBody();
        request["password"] = new string('a' , lenght);

        var response = await m_client.PostAsJsonAsync(RegisterUrl , request);

        Assert.Equal(expected , response.StatusCode);
    }


    // Built in code because a 51 character value is unreadable as a literal
    public static TheoryData<string> InvalidUsernames
    {
        get
        {
            return new TheoryData<string>
            {
                "has space" , "o'neil" , "bob\n" , "ab" , new string('a' , 51) , "josé"
            };
        }
    }


    // REG-12 : only letters, digits, underscore and dot are allowed
    [Theory]
    [MemberData(nameof(InvalidUsernames))]
    public async Task Register_InvalidUsername_ReturnsBadRequest(string username)
    {
        var request = ApiTestHelpers.NewRegisterBody();
        request["username"] = username;

        var response = await m_client.PostAsJsonAsync(RegisterUrl , request);

        await AssertInvalidAsync(response);
    }


    // REG-16 : a validation error must not echo the password back
    [Fact]
    public async Task Register_RejectedPassowrd_IsNotEchoed()
    {
        const string shortPassword = "Zq7!xk9";
        
        var request = ApiTestHelpers.NewRegisterBody();
        request["password"] = shortPassword;

        var response = await m_client.PostAsJsonAsync(RegisterUrl , request);

        await AssertInvalidAsync(response);
        Assert.DoesNotContain(shortPassword , await response.Content.ReadAsStringAsync());
    }


    private static Task AssertInvalidAsync(HttpResponseMessage response)
    {
        return ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.BadRequest , 400 , "validation");
    }

}               