using System.Net;
using System.Text.Json;
using System.Net.Http.Json;

namespace BankingSystem.Tests;

internal static class ApiTestHelpers
{
    // The database keeps data between runs, so every call returns value that were never used 
    public static Dictionary<string , object?> NewRegisterBody()
    {
        var unique = Guid.NewGuid().ToString("N")[..20];
        var username = "user_" + unique;

        return new Dictionary<string , object?>
        {
            ["username"] = username,
            ["email"] = username + "@example.com",
            ["phoneNumber"] = Random.Shared.NextInt64(100_000_000_000 , 1_000_000_000_000).ToString(),
            ["password"] = "Sup3rSecret!"
        };
    }

    public static async Task<JsonDocument> ReadBodyAsync(HttpResponseMessage response)
    {
        var responseText = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(responseText);
    }

    // Precondition of the OTP and activation cases: a brand new Pending account
    public static async Task<long> RegisterAccountAsync(HttpClient client)
    {
        string register_api = "/api/auth/register";
        var response = await client.PostAsJsonAsync(register_api , NewRegisterBody());
        response.EnsureSuccessStatusCode();

        using var body = await ReadBodyAsync(response);
        return body.RootElement.GetProperty("data").GetProperty("accountId").GetInt64();
    }

    public static async Task AssertErrorAsync(HttpResponseMessage response ,
        HttpStatusCode status, int code , string domain)
    {
        Assert.Equal(status , response.StatusCode);

        using var body = await ReadBodyAsync(response);
        Assert.False(body.RootElement.GetProperty("success").GetBoolean());

        var error = body.RootElement.GetProperty("error");
        Assert.Equal(code , error.GetProperty("code").GetInt32());
        Assert.Equal(domain , error.GetProperty("domain").GetString());
    }

    /* A fresh account for one test; the full register flow runs only
        when it must be able to log in
    */
    public static async Task<(long AccountId , string Username, string Password)> CreateAccountAsync (
        HttpClient client,
        TestDatabase database,
        bool active = true,
        string? password = null
    )
    {
        const string RegisterUrl = "/api/auth/register";
        const string Purpose = "Register";
        var RegisterBody = NewRegisterBody();

        if (password is not null) 
            RegisterBody["passowrd"] = password;

        var response = await client.PostAsJsonAsync(RegisterUrl , RegisterBody);
        response.EnsureSuccessStatusCode();

        using var body = await ReadBodyAsync(response);
        var accountId = body.RootElement.GetProperty("data").GetProperty("accountId").GetInt64();

        if (active)
        {
            const string OtpUrl = "/api/auth/otp";
            (await client.PostAsJsonAsync(OtpUrl , new {accountId , Purpose}))
                .EnsureSuccessStatusCode();

            var OtpCode = await database.GetLatestUnverifiedOtpCodeAsync(accountId , Purpose);

            
            const string VerifyUrl = "/api/auth/otp/verify";
            (await client.PostAsJsonAsync(VerifyUrl , new {accountId , OtpCode , Purpose}))
                .EnsureSuccessStatusCode();


            const string ActivateUrl = "/api/auth/activate";
            (await client.PostAsJsonAsync(ActivateUrl , new {accountId}))
                .EnsureSuccessStatusCode();
        }

        return (accountId , (string) RegisterBody["username"]! , (string) RegisterBody["password"]!);
    }


    // The User-Agent is optional so login history cases can control the device
    public static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string username,
        string password,
        string? userAgent = null
    )
    {
        const string LoginUrl = "/api/auth/login";
        var request = new HttpRequestMessage(HttpMethod.Post , LoginUrl)
        {
            Content = JsonContent.Create(new {username , password})
        };

        if (userAgent is not null)
            request.Headers.TryAddWithoutValidation("User-Agent" , userAgent);

        return client.SendAsync(request);
    }


    // For cases that need to be signed in before the behaviour under test
    public static async Task<string> LoginForTokenAsync(
        HttpClient client , string username , string password
    )
    {
        var response = await LoginAsync(client , username , password);
        Assert.Equal(HttpStatusCode.OK , response.StatusCode);

        using var body = await ReadBodyAsync(response);

        return body.RootElement.GetProperty("data").GetProperty("token").GetString()!;
    }
}