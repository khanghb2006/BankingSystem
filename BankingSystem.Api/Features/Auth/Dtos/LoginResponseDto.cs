namespace BankingSystem.Api.Features.Auth.Dtos;

// Body returned after a successful login (api_contract : POST /api/auth/login)
public record LoginResponseDto (
    string Token,
    AccountResponseDto Account
);