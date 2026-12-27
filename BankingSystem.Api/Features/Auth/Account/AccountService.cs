using System.Text;
using System.Security.Claims;
using BankingSystem.Api.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;
using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth.Account;

// Login, the signed in account and its avatar
public class AccountService : IAccountService
{
    private readonly AuthRepository m_repository;
    private readonly IConfiguration m_configuration;

    private readonly PasswordHasher<string> m_passwordHasher = new PasswordHasher<string>();

    public AccountService(AuthRepository repository, IConfiguration configuration)
    {
        this.m_repository = repository;
        this.m_configuration = configuration;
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
