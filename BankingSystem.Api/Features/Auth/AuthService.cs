using System.Text;
using System.Globalization;
using System.Security.Claims;
using BankingSystem.Api.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using BankingSystem.Api.Features.Auth.Dtos;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;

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

    private readonly IConfiguration m_configuration;
    

    private readonly PasswordHasher<string> m_passwordHasher = new PasswordHasher<string>();

    public AuthService(
        AuthRepository repository,
        IHostEnvironment environment,
        ILogger<AuthService> logger,
        IConfiguration configuration
    )
    {
        this.m_repository = repository;
        this.m_environment = environment;
        this.m_logger = logger;
        this.m_configuration = configuration;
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


    public async Task<LoginResponseDto> LoginAsync (
        LoginRequestDto request,
        string ipAddress,
        string device,
        CancellationToken cancellationToken
    )
    {
        var account = await AuthenticateAsync(request , ipAddress , device , cancellationToken);

        var profile = ToProfile(account);
        return new LoginResponseDto(IssuedToken(account) , profile);
    }


    public async Task<AccountResponseDto> GetAccountAsync (
        long accountId,
        CancellationToken cancellationToken
    )
    {
        // The token outlives the row : an accoutn deleted after login has no valid session left
        var account = await m_repository.GetCredentialsByIdAsync(accountId , cancellationToken)
            ?? throw new ApiException(StatusCodes.Status401Unauthorized , "auth" , "Authentication required");

        return ToProfile(account);
    }


    public async Task<PasswordUpdatedResponseDto> ChangePasswordAsync (
        long accountId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var account = await m_repository.GetCredentialsByIdAsync(accountId , cancellationToken)
            ?? throw new ApiException(StatusCodes.Status401Unauthorized , "auth" , "Authentication required");

        // Salted hashes can only be checked here

        var verification = m_passwordHasher.VerifyHashedPassword (
            account.Username,
            account.PasswordHash,
            request.OldPassword
        );

        if (verification == PasswordVerificationResult.Failed)
            throw new ApiException(StatusCodes.Status409Conflict , "account" , "Old password is incorrect");

        if (request.NewPassword == request.OldPassword)
            throw new ApiException(StatusCodes.Status409Conflict , "account" , "New password must differ from old password");

        var newPasswordHash = m_passwordHasher.HashPassword(account.Username , request.NewPassword);

        return await m_repository.ChangePasswordAsync(
            accountId,
            account.PasswordHash,
            newPasswordHash,
            cancellationToken
        );
    }


    public async Task<PasswordUpdatedResponseDto> ResetPasswordAsync (
        ResetPasswordRequestDto request,
        CancellationToken cancellationToken
    )
    {
        // The hasher never reads its user argument, so no account lookup is needed here:
        // the proc alone decides whether the account and the code are acceptable
        var newPasswordHash = m_passwordHasher.HashPassword(string.Empty , request.NewPassword);

        return await m_repository.ResetPasswordAsync(
            request.AccountId,
            request.OtpCode,
            newPasswordHash,
            cancellationToken
        );
    }


    public async Task<ImageUpdatedResponseDto> ChangeImageAsync (
        long accountId,
        ChangeImageRequestDto request,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.ChangeImageAsync(
            accountId , request.ImageUrl , cancellationToken
        );
    }


    public async Task<AccountResponseDto> CreateEmployeeAccountAsync (
        RegisterRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var passwordHash = m_passwordHasher.HashPassword (
            request.Username , request.Password
        );

        return await m_repository.CreateEmployeeAccountAsync (
            request.Username,
            request.Email,
            request.PhoneNumber,
            passwordHash,
            cancellationToken
        );
    }


    // Sign the identity so later request can be trusted without a server side session
    private string IssuedToken(AccountCredentials account)
    {
        var secret = m_configuration["Jwt:Secret"]
            ?? throw new InvalidOperationException("Missing configuration `Jwt:Secret`");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

        var description = new SecurityTokenDescriptor
        {
            Issuer = m_configuration["Jwt:Issuer"],
            Audience = m_configuration["Jwt:Audience"],
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("sub" , account.AccountId.ToString()),
                new Claim("username" , account.Username),
                new Claim("role" , account.Role)
            }),
            Expires = DateTime.UtcNow.AddMinutes(60),
            SigningCredentials = new SigningCredentials(key , SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(description);
    }


    // one message for both causes so usernames cannot be probed
    private static ApiException InvalidCredentials()
    {
        return new ApiException(StatusCodes.Status401Unauthorized , "auth" , "Invalid username or password");
    }


    // The only way an account leaves the service : drops the password hash
    private static AccountResponseDto ToProfile (AccountCredentials account)
    {
        return new AccountResponseDto (
            AccountId : account.AccountId,
            Username : account.Username,
            Email : account.Email,
            PhoneNumber : account.PhoneNumber,
            Role : account.Role,
            Status : account.Status,
            CreatedAt : account.CreatedAt,
            UpdatedAt : account.UpdatedAt
        );
 
    }


    // Keeps client controlled values within the column size
    private static string Truncate(string value , int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}