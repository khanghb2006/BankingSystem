using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Auth.Dtos;

/*
    Body of Post /api/auth/login. Lenghts are capped to SQL Server
        never silently truncates a username into somebody else's
*/
public record LoginRequestDto(
    [Required , MaxLength(50)] string Username,
    [Required , MaxLength(120)] string Password
) 
{
    // the generateed Tostring would write the plaintext password into log
    public override string ToString()
    {
        return $"LoginRequestDto {{Username = {Username}}}";
    }
}