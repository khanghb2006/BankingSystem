using Microsoft.AspNetCore.Identity;
using BankingSystem.Api.Common;
using BankingSystem.Api.Features.Auth.Dtos;
using System.Globalization;

namespace BankingSystem.Api.Features.Auth;

/* 
    Register and activation flow. This is where the plaintext is turned into a hash
        and where the plaintext OTP code is kept away from the response
*/
public class AuthService : IAuthService
{
    private readonly AuthRepository m_repository;
    private readonly IHostEnvironment m_environment;
    private readonly ILogger<AuthService> m_logger;

    private readonly PasswordHasher<string> m_passwordHasher = new PasswordHasher<string>();

    public AuthService(
        AuthRepository repository,
        IHostEnvironment environment,
        ILogger<AuthService> logger
    )
    {
        this.m_repository = repository;
        this.m_environment = environment;
        this.m_logger = logger;
    }

    public async Task<AccountResponseDto> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var passwordHash = m_passwordHasher.HashPassword(request.Username, request.Password);
        return await m_repository.RegisterAsync(
            request.Username,
            request.Email,
            request.PhoneNumber,
            passwordHash,
            cancellationToken
        );
    }

    public async Task<OtpResponseDto> RequestOtpAsync(
        RequestOtpDto request,
        CancellationToken cancellationToken
    )
    {
        var issuedOtp = await m_repository.GenerateOtpAsync(
            request.AccountId,
            request.Purpose,
            cancellationToken
        );

        if (m_environment.IsDevelopment())
        {
            m_logger.LogInformation(
                "Development  OTP code for account {AccountId} and purpose {Purpose} is {OtpCode}",
                request.AccountId,
                request.Purpose,
                issuedOtp.OtpCode
            );
        }

        return new OtpResponseDto(issuedOtp.OtpId, issuedOtp.ExpiresAt);
    }

    public async Task<AccountResponseDto> VerifyOtpAsync (
        VerifyOtpRequestDto request,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.VerifyOtpAsync(
            request.AccountId,
            request.OtpCode,
            request.Purpose,
            cancellationToken
        );
    }
    
    public async Task<AccountResponseDto> ActivateAsync(
        ActivateRequestDto request,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.ActivateAsync(
            request.AccountId,
            cancellationToken
        );
    }

    
    // Checks a login attempt and records it outcome in the login history
    private async Task<AccountCredentials> AuthenticateAsync (
        LoginRequestDto request,
        string ipAddress,
        string device,
        CancellationToken cancellationToken
    )
    {
        var account  = await m_repository.GetCredentialsAsync(request.Username , cancellationToken);

        // No history here
        if (account is null)
            throw InvalidCredentials();

        var verification = m_passwordHasher.VerifyHashedPassword (
            account.Username,
            account.PasswordHash,
            request.Password
        );

        var passwordMatches = verification != PasswordVerificationResult.Failed;

        var isActive = account.Status == "Active";

        await m_repository.CreateLoginHistoryAsync (
            account.AccountId,
            Truncate(ipAddress , 50),
            Truncate(device , 100),
            passwordMatches && isActive ? "Successful" : "Failed",
            cancellationToken
        );


        if (!passwordMatches)
            throw InvalidCredentials();

        
        if (!isActive)
        {
            throw new ApiException(StatusCodes.Status403Forbidden , "auth" , "Account is not active");
        }

        return account;
    }


    // one message for both causes so usernames cannot be probed
    private static ApiException InvalidCredentials()
    {
        return new ApiException(StatusCodes.Status401Unauthorized , "auth" , "Invalid username or password");
    }


    // Keeps client controlled values within the column size
    private static string Truncate(string value , int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}