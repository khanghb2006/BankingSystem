namespace BankingSystem.Api.Features.Auth;

/*
    Internal view of an account used to check a login attempt
    It carries the password hash so it lives outside Dtos
*/
public record AccountCredentials (
    long AccountId,
    string Username,
    string Email,
    string PhoneNumber,
    string PasswordHash,
    string Role,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt
)
{

    public override string ToString()
    {
        return $"AccountCredentials {{ AccountId = {AccountId} , Username = {Username} }}";
    }

}