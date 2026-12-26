using BankingSystem.Api.Features.Auth.Dtos;
using Microsoft.AspNetCore.Identity;

namespace BankingSystem.Api.Features.Auth.Registration;

// Register, OTP and activation flow. Turns the plaintext password into a hash and keeps the plaintext OTP code out of the response
public class RegistrationService : IRegistrationService
{
    private readonly AuthRepository m_repository;
    private readonly IHostEnvironment m_environment;
    private readonly ILogger<RegistrationService> m_logger;

    private readonly PasswordHasher<string> m_passwordHasher = new PasswordHasher<string>();

    public RegistrationService(AuthRepository repository, IHostEnvironment environment, ILogger<RegistrationService> logger)
    {
        this.m_repository = repository;
        this.m_environment = environment;
        this.m_logger = logger;
    }


    public async Task<AccountResponseDto> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var passwordHash = m_passwordHasher.HashPassword(request.Username, request.Password);
        return await m_repository.RegisterAsync(
            request.Username,
            request.Email,
            request.PhoneNumber,
            passwordHash,
            cancellationToken
        );
    }


    public async Task<OtpResponseDto> RequestOtpAsync(
        RequestOtpDto request,
        CancellationToken cancellationToken
    )
    {
        var issuedOtp = await m_repository.GenerateOtpAsync(
            request.AccountId,
            request.Purpose,
            cancellationToken
        );

        if (m_environment.IsDevelopment())
        {
            m_logger.LogInformation(
                "Development  OTP code for account {AccountId} and purpose {Purpose} is {OtpCode}",
                request.AccountId,
                request.Purpose,
                issuedOtp.OtpCode
            );
        }

        return new OtpResponseDto(issuedOtp.OtpId, issuedOtp.ExpiresAt);
    }


    public async Task<AccountResponseDto> VerifyOtpAsync (
        VerifyOtpRequestDto request,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.VerifyOtpAsync(
            request.AccountId,
            request.OtpCode,
            request.Purpose,
            cancellationToken
        );
    }


    
    public async Task<AccountResponseDto> ActivateAsync(
        ActivateRequestDto request,
        CancellationToken cancellationToken
    )
    {
        return await m_repository.ActivateAsync(
            request.AccountId,
            cancellationToken
        );
    }


    public async Task<AccountResponseDto> CreateEmployeeAccountAsync (
        RegisterRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var passwordHash = m_passwordHasher.HashPassword (
            request.Username , request.Password
        );

        return await m_repository.CreateEmployeeAccountAsync (
            request.Username,
            request.Email,
            request.PhoneNumber,
            passwordHash,
            cancellationToken
        );
    }
}
