using BankingSystem.Api.Features.Auth.Dtos;

namespace BankingSystem.Api.Features.Auth.Registration;

public interface IRegistrationService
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


    Task<AccountResponseDto> CreateEmployeeAccountAsync (
        RegisterRequestDto request,
        CancellationToken cancellationToken
    );
}
