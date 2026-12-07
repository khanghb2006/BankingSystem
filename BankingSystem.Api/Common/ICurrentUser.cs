namespace BankingSystem.Api.Common;

/*
    The caller identified by the JWT. Features depend on this instead of reading
        token claims, so only one class in the codebase knows how the token is shaped
*/
public interface ICurrentUser
{
    long AccountId {get;}
    string Role {get;}
}