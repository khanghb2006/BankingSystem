using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankingSystem.Tests;

// Integration tests for changing the avatar URL (Task 6), based on docs/tests/users/customer.md section 8
public class ImageTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string ImageUrl = "/api/auth/me/image";
    private const string ValidImage = "https://cdn.example.com/avatars/me.png";

    private readonly HttpClient m_client;
    private readonly TestDatabase m_database;

    public ImageTests(WebApplicationFactory<Program> factory)
    {
        this.m_client = factory.CreateClient();

        var connectionString = factory.Services.GetRequiredService<IConfiguration>()
            .GetConnectionString("BankingSystem")
            ?? throw new InvalidOperationException("Missing connection string");

        this.m_database = new TestDatabase(connectionString);
    }

    // Sends raw JSON so missing fields and wrong types can reach the server
    private Task<HttpResponseMessage> PutRawAsync(string? token, string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, ImageUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return m_client.SendAsync(request);
    }

    private Task<HttpResponseMessage> PutImageAsync(string? token, string? imageUrl)
    {
        return PutRawAsync(token, JsonSerializer.Serialize(new { imageUrl }));
    }

    // Precondition of every case: a fresh Active account that is already logged in
    private async Task<(long AccountId, string Token)> CreateAccountAsync()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        var token = await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);
        return (account.AccountId, token);
    }

    // IMG-01 : the answer names the token owner and echoes the stored URL
    [Fact]
    public async Task Change_ValidUrl_ReturnsAccountIdUrlAndUpdatedAt()
    {
        var account = await CreateAccountAsync();

        var response = await PutImageAsync(account.Token, ValidImage);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        var data = body.RootElement.GetProperty("data");

        Assert.Equal(new[] { "accountId", "imageUrl", "updatedAt" }, data.EnumerateObject().Select(p => p.Name));
        Assert.Equal(account.AccountId, data.GetProperty("accountId").GetInt64());
        Assert.Equal(ValidImage, data.GetProperty("imageUrl").GetString());

        var updatedAt = data.GetProperty("updatedAt").GetString()!;
        Assert.DoesNotContain("+", updatedAt);
        Assert.False(updatedAt.EndsWith('Z'));
    }

    // IMG-01 : the second call replaces the first one
    [Fact]
    public async Task Change_SecondCall_ReplacesUrl()
    {
        var account = await CreateAccountAsync();
        const string second = "http://cdn.example.com/avatars/new.jpg";

        await PutImageAsync(account.Token, ValidImage);
        var response = await PutImageAsync(account.Token, second);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = await ApiTestHelpers.ReadBodyAsync(response);
        Assert.Equal(second, body.RootElement.GetProperty("data").GetProperty("imageUrl").GetString());
    }

    // IMG-02
    [Fact]
    public async Task Change_WithoutToken_Returns401()
    {
        var response = await PutImageAsync(null, ValidImage);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // IMG-03 : missing, empty, too long, or a scheme the client must never put in an <img>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://cdn.example.com/me.png")]
    [InlineData("not a url")]
    public async Task Change_InvalidUrl_Returns400(string? imageUrl)
    {
        var account = await CreateAccountAsync();

        var response = await PutImageAsync(account.Token, imageUrl);

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    // IMG-03 : 2048 characters is the column size, one more is rejected
    [Theory]
    [InlineData(2048, HttpStatusCode.OK)]
    [InlineData(2049, HttpStatusCode.BadRequest)]
    public async Task Change_UrlLength_RespectsLimit(int length, HttpStatusCode expected)
    {
        var account = await CreateAccountAsync();
        var url = "https://x.io/" + new string('a', length - "https://x.io/".Length);

        var response = await PutImageAsync(account.Token, url);

        Assert.Equal(expected, response.StatusCode);
    }

    // IMG-03 : the field missing altogether, not just null
    [Fact]
    public async Task Change_EmptyBody_Returns400()
    {
        var account = await CreateAccountAsync();

        var response = await PutRawAsync(account.Token, "{}");

        await ApiTestHelpers.AssertErrorAsync(response, HttpStatusCode.BadRequest, 400, "validation");
    }

    // IMG-04 : every role owns an avatar
    [Fact]
    public async Task Change_AsEmployee_Returns200()
    {
        var account = await ApiTestHelpers.CreateAccountAsync(m_client, m_database);
        await m_database.SetAccountRoleAsync(account.AccountId, "Employee");

        // The role travels inside the token, so sign in after the change
        var token = await ApiTestHelpers.LoginForTokenAsync(m_client, account.Username, account.Password);

        var response = await PutImageAsync(token, ValidImage);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
