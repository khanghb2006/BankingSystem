using BankingSystem.Api.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth.Account;

// Login and the endpoints of the signed in account
[ApiController]
[Route("api/auth")]
public class AccountController : ControllerBase
{
    private readonly IAccountService m_accountService;
    private readonly ICurrentUser m_currentUser;

    public AccountController(IAccountService accountService, ICurrentUser currentUser)
    {
        this.m_accountService = accountService;
        this.m_currentUser = currentUser;
    }


    // POST api/auth/login
    [HttpPost("login")]
    public async Task<ApiResponse<LoginResponseDto>> Login(
        LoginRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var userAgent = Request.Headers.UserAgent.ToString();

        var device = string.IsNullOrEmpty(userAgent) ? "unknown" : userAgent;

        var result = await m_accountService.LoginAsync(request , ipAddress , device , cancellationToken);

        return ApiResponse<LoginResponseDto>.Ok(result , "Login successful");

    }


    // GET api/auth/me : the profile of whoever owns the token, never someone else's
    [Authorize]
    [HttpGet("me")]
    public async Task<ApiResponse<AccountResponseDto>> Me (CancellationToken cancellationToken)
    {
        var account = await m_accountService.GetAccountAsync(m_currentUser.AccountId , cancellationToken);
        return ApiResponse<AccountResponseDto>.Ok(account);
    }


    // PUT api/auth/me/image
    [Authorize]
    [HttpPut("me/image")]
    public async Task<ApiResponse<ImageUpdatedResponseDto>> ChangeImage (
        ChangeImageRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var result = await m_accountService.ChangeImageAsync (
            m_currentUser.AccountId,
            request,
            cancellationToken
        );

        return ApiResponse<ImageUpdatedResponseDto>.Ok(
            result, "Image updated successfully"
        );

    }
}
