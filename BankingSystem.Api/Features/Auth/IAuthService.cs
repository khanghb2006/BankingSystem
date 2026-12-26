using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth;

/*
    Login and password management are added here by later task
    Every member returns the response DTO so a controller cannot reach the plaintext
        OTP code through this contract
*/

public interface IAuthService
{
    Task<AccountResponseDto> RegisterAsync (
        RegisterRequestDto request,
        CancellationToken cancellationToken
    );

    Task<OtpResponseDto> RequestOtpAsync (
        RequestOtpDto request,
        CancellationToken cancellationToken
    );

    Task<AccountResponseDto> VerifyOtpAsync (
        VerifyOtpRequestDto request,
        CancellationToken cancellationToken
    );

    Task <AccountResponseDto> ActivateAsync (
        ActivateRequestDto request,
        CancellationToken cancellationToken
    );


    Task<LoginResponseDto> LoginAsync (
        LoginRequestDto request,
        string ipAddress,
        string device,
        CancellationToken cancellationToken
    );


    Task<AccountResponseDto> GetAccountAsync (
        long accountId,
        CancellationToken cancellationToken
    );


    Task<PasswordUpdatedResponseDto> ChangePasswordAsync (
        long accountId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken
    );


    // Public: ownership is proven by the verified OTP code, not by a token
    Task<PasswordUpdatedResponseDto> ResetPasswordAsync (
        ResetPasswordRequestDto request,
        CancellationToken cancellationToken
    );


    Task<ImageUpdatedResponseDto> ChangeImageAsync (
        long accountId,
        ChangeImageRequestDto request,
        CancellationToken cancellationToken
    );


    Task<AccountResponseDto> CreateEmployeeAccountAsync (
        RegisterRequestDto request,
        CancellationToken cancellationToken
    );
}