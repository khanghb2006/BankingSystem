using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Auth.Dtos;

/*
    Body of POST /api/auth/password/reset. The caller has no token, so the verified OTP code
        is the proof that they are the one who passed the verification step
*/
public record ResetPasswordRequestDto (
    [Range(1 , long.MaxValue)] long AccountId,
    [Required , RegularExpression(@"^[0-9]{6}\z")] string OtpCode,
    [Required , StringLength(128 , MinimumLength = 8)] string NewPassword
)
{
    // The generated ToString would write the OTP code and the plaintext password into the log
    public override string ToString()
    {
        return $"ResetPasswordRequestDto {{ AccountId = {AccountId} }}";
    }
}
