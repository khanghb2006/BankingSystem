using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using System.Text.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Components;

namespace BankingSystem.Tests;

// Integration tests for password management (UC-03) base one docs/tests/auth/password.md
public class PasswordTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string ChangeUrl = "/api/auth/password/change";
    private const string NewPassword = "N3wSecret!2026";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public PasswordTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        var connectionString = factory.Services.GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase (connectionString);
    }


    // Precondition of every case : a fresh Active account that is already logged in
    private async Task <(long AccountId , string Username , string Password , string Token)> CreateAccountAsync()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);

        var token = await ApiTestHelpers.LoginForTokenAsync(m_client , account.Username , account.Password);

        return (account.AccountId , account.Username , account.Password , token);
    }


    private Task<HttpResponseMessage> LoginAsync (string username , string password)
    {
        return ApiTestHelpers.LoginAsync(m_client , username , password);
    }


    private Task<HttpResponseMessage> ChangeAsync(
        string? token , string oldPassword , string newPassword
    )
    {
        return PostChangeAsync(token , JsonSerializer.Serialize(new {oldPassword , newPassword}));
    }


    // Sends the text as is, so missing fileds and broken JSON can reach the server
    private Task<HttpResponseMessage>PostChangeAsync(string? token , string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Post , ChangeUrl)
        {
            Content = new StringContent(json , Encoding.UTF8 , "application/json")
        };

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer" , token);

        return m_client.SendAsync(request);
    }


    // CHG-03 : the answer names the token owner and carries nothing about the password
    [Fact]
    public async Task Change_ValidRequest_ReturnsAccountIdAndUpdatedAt()
    {
        var account = await CreateAccountAsync();

        var response = await ChangeAsync(account.Token , account.Password , NewPassword);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);

        var data = body.RootElement.GetProperty("data");

        // An exact list of keys also proves no password or hash field slipped in
        Assert.Equal(new[] {"accountId" , "updatedAt"} , data.EnumerateObject().Select(p => p.Name));
        Assert.Equal(account.AccountId , data.GetProperty("accountId").GetInt64());
    
        var updatedAt = data.GetProperty("updatedAt").GetString()!;
        Assert.DoesNotContain("+" , updatedAt);
        Assert.False(updatedAt.EndsWith('Z'));
    }


    // CHG-02 , CHG-03 : only the new password works, it is stored hashed
    [Fact]
    public async Task Change_Success_OnlyNewPasswordLogsIn()
    {
        var account = await CreateAccountAsync();
        var oldHash = await m_database.GetPasswordHashAsync(account.AccountId);

        var response = await ChangeAsync(account.Token , account.Password , NewPassword);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        var newHash = await m_database.GetPasswordHashAsync(account.AccountId);

        Assert.NotEqual(oldHash , newHash);
        Assert.NotEqual(NewPassword , newHash);

        Assert.Equal(
            HttpStatusCode.Unauthorized , 
            (await LoginAsync(account.Username , account.Password)).StatusCode
        );

        Assert.Equal(
            HttpStatusCode.OK ,
            (await LoginAsync(account.Username , NewPassword)).StatusCode
        );
    }


    // CHG-05 , CHG-06 , CHG-07 : a refused change leaves the stored hash untouched
    [Theory]
    [InlineData("WrongPassword" , NewPassword)]
    [InlineData("SUP3RSECRET!" , NewPassword)]
    [InlineData("Sup3rSecret!" , "Sup3rSecret!")]
    public async Task Change_BusinessRuleBroken_ReturnsConflict(
        string oldPassword , string newPassword
    )
    {
        var account = await CreateAccountAsync();
        var oldHash = await m_database.GetPasswordHashAsync(account.AccountId);

        var response = await ChangeAsync(account.Token , oldPassword , newPassword);

        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.Conflict , 409 , "account");

        Assert.Equal(oldHash , await m_database.GetPasswordHashAsync(account.AccountId));
    }


    // CHG-08 : without a token there is no account to change
    [Fact] 
    public async Task Change_WithoutToken_ReturnsUnauthorized()
    {
        var response = await ChangeAsync(token : null , "Sup3rSecret!" , NewPassword);

        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.Unauthorized , 401 , "auth");
    }


    // CHG-09 : a tampered token changes nothing
    [Fact]
    public async Task Change_TemperedToken_ReturnsUnauthorized()
    {
        var account = await CreateAccountAsync();
        var oldHash = await m_database.GetPasswordHashAsync(account.AccountId);

        // A character in the middle of the signature always carries real bits
        var characters = account.Token.ToCharArray();
        var position = account.Token.LastIndexOf('.') + 10;
        characters[position] = characters[position] == 'A' ? 'B' : 'A';

        var response = await ChangeAsync(new string(characters) , account.Password , NewPassword);

        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.Unauthorized , 401 , "auth");
        Assert.Equal(oldHash , await m_database.GetPasswordHashAsync(account.AccountId));
    }


    // CHG-11 : an accountId smuggled into the body is ignored the token decides
    [Fact]
    public async Task Change_AccountIdInBody_OnlyChangesTokenOwner()
    {
        var owner = await CreateAccountAsync();
        var victim = await CreateAccountAsync();

        var victimHash = await m_database.GetPasswordHashAsync(victim.AccountId);

        var json = JsonSerializer.Serialize(new
        {
            accountId = victim.AccountId,
            oldPassword = owner.Password,
            newPassword = NewPassword
        });

        var response = await PostChangeAsync(owner.Token , json);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);
        Assert.Equal(victimHash , await m_database.GetPasswordHashAsync(victim.AccountId));
        Assert.Equal(
            HttpStatusCode.OK,
            (await LoginAsync(owner.Username , NewPassword)).StatusCode
        );
    }


    // CHG-13 to CHG-17 : malformed input stops at the DTO
    [Theory]
    [InlineData("""{"newPassword":"N3wSecret!2026"}""")]                                 // CHG-13
    [InlineData("""{"oldPassword":"Sup3rSecret!"}""")]
    [InlineData("""{"oldPassword":"","newPassword":"N3wSecret!2026"}""")]
    [InlineData("""{"oldPassword":"Sup3rSecret!","newPassword":""}""")]
    [InlineData("""{"oldPassword":"Sup3rSecret!","newPassword":"Short1!"}""")]           // CHG-14 : 7 characters
    [InlineData("LONG_NEW_PASSWORD")]                                                    // CHG-14 : 129 characters
    [InlineData("LONG_OLD_PASSWORD")]                                                    // CHG-15
    [InlineData("""{"oldPassword":"Sup3rSecret!","newPassword":"        "}""")]          // CHG-16
    [InlineData("")]                                                                     // CHG-17 : empty body
    [InlineData("""{"oldPassword":""")]                                                  // CHG-17 : broken JSON
    public async Task Change_InvalidBody_ReturnsBadRequest(string json)
    {
        // InlineData only accepts constants so long values are built here
        var tooLong = new string('a' , 129);
        json = json switch
        {
            "LONG_NEW_PASSWORD" => JsonSerializer.Serialize(new {oldPassword = "Sup3rSecret!" , newPassword = tooLong}),
            "LONG_OLD_PASSWORD" => JsonSerializer.Serialize(new {oldPassword = tooLong , newPassword = NewPassword}),
            _ => json
        };

        var account = await CreateAccountAsync();
        var oldHash = await m_database.GetPasswordHashAsync(account.AccountId);

        var response = await PostChangeAsync(account.Token , json);

        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.BadRequest , 400 , "validation");
        Assert.Equal(oldHash , await m_database.GetPasswordHashAsync(account.AccountId));
    }


    // CHG-14 control : both length limits are themselves accepted
    [Theory]
    [InlineData(8)]
    [InlineData(128)]
    public async Task Change_NewPasswordAtLengthLimit_Succeeds(int length)
    {
        var account = await CreateAccountAsync();

        var response = await ChangeAsync(account.Token , account.Password , new string('a' , length));

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);
    }


    // CHG-18 : the validation message names fields, never echoes their values
    [Fact]
    public async Task Change_InvalidBody_MessageDoesNotEchoPassword()
    {
        const string password = "Obvious-Secret-Value-2026";
        var account = await CreateAccountAsync();

        var response = await ChangeAsync(account.Token , oldPassword : "" , password);

        Assert.Equal(HttpStatusCode.BadRequest , response.StatusCode);
        Assert.DoesNotContain(password , await response.Content.ReadAsStringAsync());
    }


    // RST-01 : no token needed, and the answer carries nothing about the password
    [Fact]
    public async Task Reset_VerifiedCode_ReturnsAccountIdAndUpdatedAt()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var otpCode = await VerifyOtpAsync(account.AccountId);

        var response = await ResetAsync(account.AccountId , otpCode , NewPassword);

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        var data = body.RootElement.GetProperty("data");

        Assert.Equal(new[] {"accountId" , "updatedAt"} , data.EnumerateObject().Select(p => p.Name));
        Assert.Equal(account.AccountId , data.GetProperty("accountId").GetInt64());
    }


    // RST-02 , RST-03 : only the new password works, it is stored hashed
    [Fact]
    public async Task Reset_Success_OnlyNewPasswordLogsIn()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var oldHash = await m_database.GetPasswordHashAsync(account.AccountId);
        var otpCode = await VerifyOtpAsync(account.AccountId);

        var response = await ResetAsync(account.AccountId , otpCode , NewPassword);
        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        var newHash = await m_database.GetPasswordHashAsync(account.AccountId);
        Assert.NotEqual(oldHash , newHash);
        Assert.NotEqual(NewPassword , newHash);

        Assert.Equal(HttpStatusCode.Unauthorized , (await LoginAsync(account.Username , account.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK , (await LoginAsync(account.Username , NewPassword)).StatusCode);
    }


    // RST-04 : no code was ever requested
    [Fact]
    public async Task Reset_WithoutOtp_IsRefused()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);

        await AssertResetRefusedAsync(account.AccountId , "123456");
    }


    // RST-05 : even the right code is useless before the verify step
    [Fact]
    public async Task Reset_CodeNotVerified_IsRefused()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var otpCode = await RequestOtpAsync(account.AccountId , "PasswordReset");

        await AssertResetRefusedAsync(account.AccountId , otpCode);
    }


    // RST-06 , RST-18 : knowing the account id is not enough while the owner's code is verified
    [Fact]
    public async Task Reset_WrongCodeAfterVerify_IsRefused()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var otpCode = await VerifyOtpAsync(account.AccountId);
        var wrongCode = otpCode == "000000" ? "111111" : "000000";

        await AssertResetRefusedAsync(account.AccountId , wrongCode);
    }


    // RST-07 : a verified code still dies with its lifetime
    [Fact]
    public async Task Reset_ExpiredCode_IsRefused()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var otpCode = await VerifyOtpAsync(account.AccountId);
        await m_database.ExpireOtpAsync(account.AccountId);

        await AssertResetRefusedAsync(account.AccountId , otpCode);
    }


    // RST-08 : a code verified for registration cannot reset a password
    [Fact]
    public async Task Reset_RegisterCode_IsRefused()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database , active : false);
        var otpCode = await VerifyOtpAsync(account.AccountId , "Register");

        await AssertResetRefusedAsync(account.AccountId , otpCode);
    }


    // RST-09 : one verification pays for one reset
    [Fact]
    public async Task Reset_SameCodeTwice_IsRefused()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var otpCode = await VerifyOtpAsync(account.AccountId);

        var first = await ResetAsync(account.AccountId , otpCode , NewPassword);
        Assert.Equal(HttpStatusCode.OK , first.StatusCode);

        await AssertResetRefusedAsync(account.AccountId , otpCode);
    }


    // RST-10 : a verified code only opens its own account
    [Fact]
    public async Task Reset_CodeOfAnotherAccount_IsRefused()
    {
        var owner = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var victim = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var otpCode = await VerifyOtpAsync(owner.AccountId);

        await AssertResetRefusedAsync(victim.AccountId , otpCode);
    }


    // RST-11 : a disabled account stays closed even with a verified code
    [Fact]
    public async Task Reset_DisabledAccount_IsRefused()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var otpCode = await VerifyOtpAsync(account.AccountId);
        await m_database.SetAccountStatusAsync(account.AccountId , "Disabled");

        var response = await ResetAsync(account.AccountId , otpCode , NewPassword);

        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.Conflict , 150015 , "account");
    }


    // RST-12 : an unknown account
    [Fact]
    public async Task Reset_UnknownAccount_ReturnsNotFound()
    {
        var response = await ResetAsync(long.MaxValue , "123456" , NewPassword);

        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.NotFound , 150000 , "account");
    }


    // RST-15 , RST-17 , RST-19 : malformed input stops at the DTO
    [Theory]
    [InlineData("""{"otpCode":"123456","newPassword":"N3wSecret!2026"}""")]                     // RST-15
    [InlineData("""{"accountId":0,"otpCode":"123456","newPassword":"N3wSecret!2026"}""")]
    [InlineData("""{"accountId":-1,"otpCode":"123456","newPassword":"N3wSecret!2026"}""")]
    [InlineData("")]                                                                            // RST-17 : empty body
    [InlineData("""{"accountId":""")]                                                           // RST-17 : broken JSON
    [InlineData("""{"accountId":1,"newPassword":"N3wSecret!2026"}""")]                          // RST-19
    [InlineData("""{"accountId":1,"otpCode":"12345","newPassword":"N3wSecret!2026"}""")]
    [InlineData("""{"accountId":1,"otpCode":"12345a","newPassword":"N3wSecret!2026"}""")]
    public async Task Reset_InvalidBody_ReturnsBadRequest(string json)
    {
        var response = await PostResetAsync(json);

        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.BadRequest , 400 , "validation");
    }


    // RST-16 : a rejected password must not burn the verified code
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Short1!")]
    [InlineData("LONG_PASSWORD")]
    public async Task Reset_InvalidPassword_KeepsTheCodeUsable(string? newPassword)
    {
        if (newPassword == "LONG_PASSWORD")
            newPassword = new string('a' , 129);

        var account = await ApiTestHelpers.CreateAccountAsync(m_client , m_database);
        var otpCode = await VerifyOtpAsync(account.AccountId);

        var rejected = await ResetAsync(account.AccountId , otpCode , newPassword);
        await ApiTestHelpers.AssertErrorAsync(rejected , HttpStatusCode.BadRequest , 400 , "validation");

        var retried = await ResetAsync(account.AccountId , otpCode , NewPassword);
        Assert.Equal(HttpStatusCode.OK , retried.StatusCode);
    }


    // Step 1 of the forgotten password flow; the code is read from the database because
    // the API never returns it
    private async Task<string> RequestOtpAsync(long accountId , string purpose)
    {
        (await m_client.PostAsJsonAsync("/api/auth/otp" , new {accountId , purpose}))
            .EnsureSuccessStatusCode();

        return await m_database.GetLatestUnverifiedOtpCodeAsync(accountId , purpose);
    }


    // Steps 1 and 2; returns the code the server has accepted
    private async Task<string> VerifyOtpAsync(long accountId , string purpose = "PasswordReset")
    {
        var otpCode = await RequestOtpAsync(accountId , purpose);

        (await m_client.PostAsJsonAsync("/api/auth/otp/verify" , new {accountId , otpCode , purpose}))
            .EnsureSuccessStatusCode();

        return otpCode;
    }


    private Task<HttpResponseMessage> ResetAsync(long accountId , string otpCode , string? newPassword)
    {
        return PostResetAsync(JsonSerializer.Serialize(new {accountId , otpCode , newPassword}));
    }


    private Task<HttpResponseMessage> PostResetAsync(string json)
    {
        return m_client.PostAsync(
            "/api/auth/password/reset",
            new StringContent(json , Encoding.UTF8 , "application/json")
        );
    }


    // Refused for a missing proof, and the stored hash is untouched
    private async Task AssertResetRefusedAsync(long accountId , string otpCode)
    {
        var oldHash = await m_database.GetPasswordHashAsync(accountId);

        var response = await ResetAsync(accountId , otpCode , NewPassword);

        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.Conflict , 150010 , "account");
        Assert.Equal(oldHash , await m_database.GetPasswordHashAsync(accountId));
    }
}
