using System.Net;
using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

/*
    Integration tests for POST /api/auth/login based on (docs/test/login.md)
*/

public class LoginTests : IClassFixture<WebApplicationFactory<Program>>
{
    
    private const string LoginUrl = "/api/auth/login";
    private const string Purpose = "Register";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;
    private readonly IConfiguration m_configuration;

    public LoginTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();
        this.m_configuration = factory.Services.GetRequiredService<IConfiguration>();

        var connectionString = m_configuration.GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(connectionString);
    }


    // LOG-01 : an Active account with the right password receives a token and its profie
    [Fact]
    public async Task Login_ActivateAccount_ReturnsTokenAndProfile()
    {
        var account = await CreateAccountAsync(active : true);

        var response = await LoginAsync(account.Username , account.Password);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        var data = body.RootElement.GetProperty("data");

        Assert.False(string.IsNullOrEmpty(data.GetProperty("token").GetString()));
        Assert.Equal(account.Username , data.GetProperty("account").GetProperty("username").GetString());
        Assert.Equal("Active" , data.GetProperty("account").GetProperty("status").GetString());
    }


    // LOG-02 : neither the password nor its hash may leave the server
    [Fact] 
    public async Task Login_Success_BodyHasNoPasswordOrHash()
    {
        var account = await CreateAccountAsync(active : true);

        var response = await LoginAsync(account.Username , account.Password);

        var text = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(account.Password , text);
        Assert.DoesNotContain(await m_database.GetPasswordHashAsync(account.AccountId) , text);

        using var body = JsonDocument.Parse(text);
        Assert.Empty(FindSensitiveKeys(body.RootElement));
    }


    // LOG-03 , LOG-05 : a successful login is recorded with the caller's device
    [Theory]
    [InlineData("BankingSystem.Tests/1.0" , "BankingSystem.Tests/1.0")]
    [InlineData(null , "unknown")] // No userAgent header
    public async Task Login_Success_RecordsSuccessfulHistory(string? userAgent , string expectedDevice)
    {
        var account = await CreateAccountAsync(active : true);

        var response = await LoginAsync(account.Username , account.Password , userAgent);
        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        var history = await m_database.GetLatestLoginHistoryAsync(account.AccountId);

        Assert.NotNull(history);
        Assert.Equal("Successful" , history.Status);
        Assert.Equal(expectedDevice , history.Device);
        Assert.False(string.IsNullOrEmpty(history.IpAddress));
    }


    // LOG-04 : the token carries the identity later request will trust
    [Fact]
    public async Task Login_Success_TokenHasExpectedClaims()
    {
        var account = await CreateAccountAsync(active : true);
        var calledAt = DateTime.UtcNow;

        var token = new JsonWebToken(await LoginForTokenAsync(account.Username , account.Password));

        Assert.Equal(account.AccountId.ToString() , token.Subject);
        Assert.Equal(account.Username , token.GetClaim("username").Value);

        Assert.Equal("Customer" , token.GetClaim("role").Value);
        Assert.Equal(m_configuration["Jwt:Issuer"] , token.Issuer);

        Assert.Contains(m_configuration["Jwt:Audience"] , token.Audiences);
        Assert.InRange(token.ValidTo , calledAt.AddMinutes(59) , calledAt.AddMinutes(61));   
    }


    // LOG-06 : a wrong password is refused with the generic message and leaves a failed row
    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorizedAndRecordsFailure()
    {
        var account = await CreateAccountAsync(active : true);

        var response = await LoginAsync(account.Username , "WrongPassword");

        await AssertRejectedAsync(response , HttpStatusCode.Unauthorized);

        Assert.Equal("Failed" , (await m_database.GetLatestLoginHistoryAsync(account.AccountId))?.Status);
    }


    // LOG-07 , LOG-08 : an unknown username looks exactly like a wrong password
    [Fact]
    public async Task Login_UnknownUsername_IsIndistinguishableFromWrongPassword()
    {
        var account  = await CreateAccountAsync(active : true);

        var wrongPassword = await LoginAsync(account.Username , "WrongPassword");
        var unknownUser = await LoginAsync("unknownUser" , "WrongPassword");

        Assert.Equal(await ReadMessageAsync(wrongPassword) , await ReadMessageAsync(unknownUser));

        await AssertRejectedAsync(unknownUser , HttpStatusCode.Unauthorized);
    }


    // LOG-09 : a Pending account with the right password is refused and recorded as Failed
    [Fact]
    public async Task Login_PendingAccount_ReturnsForbiddenAndRecordsFailure()
    {
        var account = await CreateAccountAsync(active : false);

        var response = await LoginAsync(account.Username , account.Password);

        await AssertRejectedAsync(response , HttpStatusCode.Forbidden);

        Assert.Equal("Failed" , (await m_database.GetLatestLoginHistoryAsync(account.AccountId))?.Status);
    }


    // LOG-10 : without the password nobody learns the account is Pending
    [Fact]
    public async Task Login_PendingAccountWrongPassword_ReturnsUnauthorized()
    {
        var account = await CreateAccountAsync(active : false);

        var response = await LoginAsync(account.Username , "WrongPassword");

        await AssertRejectedAsync(response , HttpStatusCode.Unauthorized);
    }


    // LOG-11 : any status other than Active blocks the login
    [Theory]
    [InlineData("Locked")]
    [InlineData("Disabled")]
    public async Task Login_AccountNoLongerActive_ReturnsForbidden(string status)
    {
        var account = await CreateAccountAsync(active : true);
        await m_database.SetAccountStatusAsync(account.AccountId , status);

        var response = await LoginAsync(account.Username , account.Password);

        await AssertRejectedAsync(response , HttpStatusCode.Forbidden);
    }


    // LOG-12 : password are case sensitive
    [Fact] 
    public async Task Login_PasswordWithDifferentCase_ReturnsUnauthorized()
    {
        var account = await CreateAccountAsync(active : true);

        var response = await LoginAsync(account.Username , account.Password.ToUpperInvariant());

        await AssertRejectedAsync(response , HttpStatusCode.Unauthorized);
    }


    // LOG-13 : every attempt is recorded, failure do not lock the account yet 
    [Fact]
    public async Task Login_ThreeFailuresThenSuccess_RecordsVeryAttempt()
    {
        var account = await CreateAccountAsync(active : true);

        for (var attempt = 0; attempt < 3 ; attempt++)
        {
            var failed = await LoginAsync(account.Username , "WrongPassword");
            Assert.Equal(HttpStatusCode.Unauthorized , failed.StatusCode);
        }

        var response = await LoginAsync(account.Username , account.Password);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);
        Assert.Equal(3 , await m_database.CountLoginHistoryAsync(account.AccountId , "Failed"));
        Assert.Equal(1 , await m_database.CountLoginHistoryAsync(account.AccountId , "Successful"));
    }


    //Precondion of every case : a fresh account , Active when the full register flow is run
    private async Task<(long AccountId , string Username , string Password)> CreateAccountAsync(bool active , string? password = null)
    {
        var registerBody = ApiTestHelpers.NewRegisterBody();

        if (password is not null)
            registerBody["password"] = password;

        string RegisterUrl = "/api/auth/register";

        var response = await m_client.PostAsJsonAsync(RegisterUrl , registerBody);
        response.EnsureSuccessStatusCode();
    
        using var body = await ApiTestHelpers.ReadBodyAsync(response);

        var accountId = body.RootElement.GetProperty("data").GetProperty("accountId").GetInt64();

        if (active)
        {
            string OtpUrl = "/api/auth/otp";
            (await m_client.PostAsJsonAsync(OtpUrl , new {accountId , Purpose}))
                .EnsureSuccessStatusCode();

            var OtpCode = await m_database.GetLatestUnverifiedOtpCodeAsync(accountId , Purpose);

            string VerifyUrl = "/api/auth/otp/verify";
            (await m_client.PostAsJsonAsync(VerifyUrl , new {accountId , OtpCode , Purpose}))
                .EnsureSuccessStatusCode();

            string ActivateUrl = "/api/auth/activate";
            (await m_client.PostAsJsonAsync(ActivateUrl , new{accountId}))
                .EnsureSuccessStatusCode();
        }

        return (
            accountId,
            (string) registerBody["username"]!,
            (string) registerBody["password"]!
        );
    }


    [Theory]
    [InlineData("""{"password":"Sup3rSecret!"}""")]
    [InlineData("""{"username":"someone"}""")]
    [InlineData("""{"username":"","password":"Sup3rSecret!"}""")]
    [InlineData("""{"username":"someone","password":""}""")]
    [InlineData("LONG_USERNAME")]      // LOG-15 : 51 characters would be truncated by SQL Server
    [InlineData("LONG_PASSWORD")]      // LOG-16 : 129 characters
    [InlineData("")]                   // LOG-17 : empty body
    [InlineData("""{"username":""")]   // LOG-17 : broken JSON
    public async Task Login_InvalidBody_ReturnsBadRequest(string json)
    {
        // InlineData only accepts constants so long values are build here
        json = json switch
        {
            "LONG_USERNAME" => JsonSerializer.Serialize(new {username = new string('a' , 51) , password = "Sup3rSecret!"}),
            "LONG_PASSWORD" => JsonSerializer.Serialize(new {username = "someone" , password = new string ('a' , 129)}),
            _ => json
        };

        var response = await PostRawAsync(json);
        
        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.BadRequest , 400 , "validation");
    }


    // LOG-16 boundary : the longest password registration accepts must also log in 
    [Fact]
    public async Task Login_PasswordAtRegistrationMaxLength_Succeeds()
    {
        var account = await CreateAccountAsync(active : true , password : new string ('a' , 128));

        var response = await LoginAsync(account.Username , account.Password);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);
    }


    // LOG-18 : the validation message names fields never echoes their values
    [Fact]
    public async Task Login_InvalidBody_MessageDoesNotEchoPassword()
    {
        const string password = "Obvious-Secret-Value-2026";

        var response = await LoginAsync("" , password);

        Assert.Equal(HttpStatusCode.BadRequest , response.StatusCode);
        Assert.DoesNotContain(password , await response.Content.ReadAsStringAsync());
    }


    // LOG-19 : SQL Injection in the username is just an unknown username
    [Fact]
    public async Task Login_SqlinjectionUsername_ReturnsUnauthorized()
    {
        var response = await LoginAsync(" OR 1=1 --" , "anything");

        await AssertRejectedAsync(response , HttpStatusCode.Unauthorized);
    }


    // LOG-20 : a long User-Agent is cut to the column size instead of failing the login
    [Fact]
    public async Task Login_LongUserAgent_IsTruncated()
    {
        var account = await CreateAccountAsync(active : true);

        var userAgent = new string ('a' , 150);

        var response = await LoginAsync(account.Username , account.Password , userAgent);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);
        Assert.Equal(userAgent[..100] , (await m_database.GetLatestLoginHistoryAsync(account.AccountId))?.Device);
    }


    // LOG-21 : the default collation ignores case , the stored username is what comes back
    [Fact]
    public async Task Login_UsernameDifferentCase_ReturnsStoredUsername()
    {
        var account = await CreateAccountAsync(active : true);

        var response = await LoginAsync(account.Username.ToUpperInvariant() , account.Password);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);

        Assert.Equal(account.Username , 
            body.RootElement.GetProperty("data").GetProperty("account").GetProperty("username").GetString());
    }


    // LOG-22 : SQL server ignores trailing spaces when comparing strings
    [Fact]
    public async Task Login_UsernameWithTrailingSpaces_Succeeds()
    {
        var account = await CreateAccountAsync(active : true);

        var response = await LoginAsync(account.Username + " " , account.Password);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);
    }


    // LOG-23 : loggin in again does not invalidate anything
    [Fact]
    public async Task Login_Twice_BothSuccess()
    {
        var account = await CreateAccountAsync(active : true);

        Assert.False(string.IsNullOrEmpty(await LoginForTokenAsync(account.Username , account.Password)));
        Assert.False(string.IsNullOrEmpty(await LoginForTokenAsync(account.Username , account.Password)));
    }

    // A custome User-Agent per request, so the device column can be checked
    private Task<HttpResponseMessage> LoginAsync(string username , string password , string? userAgent = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post , LoginUrl)
        {
            Content = JsonContent.Create(new {username , password})
        };

        if (userAgent is not null) 
            request.Headers.TryAddWithoutValidation("User-Agent" , userAgent);

        return m_client.SendAsync(request);
    } 

    private async Task<string> LoginForTokenAsync(string username , string password)
    {
        var response = await LoginAsync(username , password);
        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        return body.RootElement.GetProperty("data").GetProperty("token").GetString()!;
    }


    // Every key, at any depth whose name hints at a password or a hash
    private static List<string> FindSensitiveKeys(JsonElement element)
    {
        var found = new List<string>();

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach(var property in element.EnumerateObject())
            {
                var name = property.Name.ToLowerInvariant();

                if (name.Contains("password") || name.Contains("hash"))
                    found.Add(property.Name);

                found.AddRange(FindSensitiveKeys(property.Value));
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var items in element.EnumerateArray())
                found.AddRange(FindSensitiveKeys(items));
        }

        return found;
    }


    private static async Task<string?> ReadMessageAsync(HttpResponseMessage response)
    {
        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        return body.RootElement.GetProperty("message").GetString();
    }

    
    // Sends the text as is, no missing field and broken JSON can reach the sever
    private Task<HttpResponseMessage> PostRawAsync(string json)
    {
        return m_client.PostAsync(LoginUrl , new StringContent(json , Encoding.UTF8 , "application/json"));
    }


    // A refused login carries the auth error and never a token
    private static async Task AssertRejectedAsync(HttpResponseMessage response , HttpStatusCode status)
    {
        await ApiTestHelpers.AssertErrorAsync(response , status , (int) status , "auth");
        Assert.DoesNotContain("token" , await response.Content.ReadAsStringAsync());
    }
}