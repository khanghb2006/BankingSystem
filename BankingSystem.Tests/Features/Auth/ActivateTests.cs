using System.Net;
using System.Text;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

/*
    Integration for POST /api/auth/activate based on (docs/tests/auth/activate.md)
*/
public class ActivateTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Purpose = "Register";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public ActivateTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        var connectionString = factory.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(connectionString);
    }

    // ACT-01 : an account whose Register OTP was verified becomes Active
    [Fact]
    public async Task Activate_AfterOtpVerified_ReturnsActiveAccount()
    {
        var accountId = await RegisterVerifiedAccountAsync();
        var response = await m_client.PostAsJsonAsync("/api/auth/activate" , new {accountId});

        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        var data = body.RootElement.GetProperty("data");
        Assert.Equal("Active" , data.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null , data.GetProperty("updatedAt").ValueKind);
        Assert.Equal("Active" , await m_database.GetAccountStatusAsync(accountId));
    }

    // ACT-03 , ACT-04 : without a verified OTP the account must stay in Pending
    [Theory]
    [InlineData(false)] // ACT-04 : no OTP was ever request
    [InlineData(true)] // ACT-03 : an OTP was requested but not never verified
    public async Task Activate_WithoutVerifiedOtp_ReturnsConflict(bool requestOtp)
    {
        var accountId = await ApiTestHelpers.RegisterAccountAsync(m_client);

        if (requestOtp)
        {
            (await m_client.PostAsJsonAsync("/api/auth/otp" , new{accountId , Purpose}))
                .EnsureSuccessStatusCode();
        }

        var response = await ActivateAsync(accountId);

        await AssertNotVerifiedAsync(response);
        Assert.Equal("Pending" , await m_database.GetAccountStatusAsync(accountId));
    }

    // ACT-05 : a verified OTP is good for one activation only
    [Fact]
    public async Task Activate_Twice_SecondCallReturnsConflict()
    {
        var accountId = await RegisterVerifiedAccountAsync();
        (await ActivateAsync(accountId)).EnsureSuccessStatusCode();

        var response = await ActivateAsync(accountId);

        await AssertNotVerifiedAsync(response);
        Assert.Equal("Active" , await m_database.GetAccountStatusAsync(accountId));
    }


    //ACT-06 : a verified OTP of one account must not unlock o=another
    [Fact] 
    public async Task Activate_WithOtpOfAnotherAccount_ReturnsConflict()
    {
        var accountA = await ApiTestHelpers.RegisterAccountAsync(m_client);
        var accountB = await RegisterVerifiedAccountAsync();

        var response = await ActivateAsync(accountA);
        await AssertNotVerifiedAsync(response);

        Assert.Equal("Pending" , await m_database.GetAccountStatusAsync(accountA));
        (await ActivateAsync(accountB)).EnsureSuccessStatusCode();
    }



    // ACT-09 : an unusable account id is stopped at the API bundary
    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"accountId":0}""")]
    [InlineData("""{"accountId":-5}""")]
    public async Task Activate_InvalidAccountId_ReturnsBadRequest(string json)
    {
        var content = new StringContent(json , Encoding.UTF8 , "application/json");
        var response = await m_client.PostAsJsonAsync("/api/auth/activate" , content);

        await ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.BadRequest , 400 , "validation");
    }


    private static Task AssertNotVerifiedAsync(HttpResponseMessage response)
    {
        return ApiTestHelpers.AssertErrorAsync(response , HttpStatusCode.Conflict , 110010 , "account");
    }

    private Task<HttpResponseMessage> ActivateAsync(long accountId)
    {
        return m_client.PostAsJsonAsync("/api/auth/activate" , new {accountId});
    }

    // Precondition share by the Active cases : a Pending account with a verified Register OTP
    private async Task<long> RegisterVerifiedAccountAsync()
    {
        var accountId = await ApiTestHelpers.RegisterAccountAsync(m_client);

        string opt_api = "/api/auth/otp";
        (await m_client.PostAsJsonAsync(opt_api , new {accountId , Purpose}))
            .EnsureSuccessStatusCode();

        var otpCode = await m_database.GetLatestUnverifiedOtpCodeAsync(accountId , Purpose);
        
        string verify_otp_api = "/api/auth/otp/verify";
        (await m_client.PostAsJsonAsync(verify_otp_api , new {accountId , otpCode , Purpose}))
            .EnsureSuccessStatusCode();

        return accountId;
    }
}