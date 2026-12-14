using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Auth.Dtos;

/*
    Body of POST /api/auth/password/change
    There is no account id on purpose : it comes from the token so a caller
        only ever change their own password
*/
public record ChangePasswordRequestDto (
    [Required , MaxLength(128)] string OldPassword,
    [Required , StringLength(128 , MinimumLength = 8)] string NewPassword
)
{
    // The generated ToString would write both plaintext password into the log
    public override string ToString()
    {
        return "ChangePasswordRequestDto";   
    }
}