using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace BankingSystem.Api.Common;

// Reads the caller from the token of current request
public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor m_httpContextAccessor;

    public CurrentUser (IHttpContextAccessor httpContextAccessor)
    {
        this.m_httpContextAccessor = httpContextAccessor;
    }

    public long AccountId
    {
        get { return long.Parse(ReadClaim("sub")); }
    }

    public string Role
    {
        get { return ReadClaim("role"); }
    }

    
    /*
        Only used behind Authorize where every token we signed carries these claims
        A missing claim therefore mean a coding mistake
    */

    private string ReadClaim(string claimType)
    {
        return m_httpContextAccessor.HttpContext?.User.FindFirstValue(claimType)
            ?? throw new InvalidOperationException (
                $"Claim `{claimType}` is missing"
            );
    }
}