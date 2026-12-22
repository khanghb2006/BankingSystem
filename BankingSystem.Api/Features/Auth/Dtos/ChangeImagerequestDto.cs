using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Api.Features.Auth.Dtos;

/*
    Body of PUT /api/auth/me/image
*/

public record ChangeImageRequestDto (
    [Required, MaxLength(2048), RegularExpression(@"^https?://\S+$")] string ImageUrl
);