/**
    Authentication: Reset Password
    Description : This stored procedure is used to reset the password for a user account.
*/

USE BankingSystem;
GO

/* 
    Input:
        @account_id : The account ID of the user.
        @new_password : The new password for the user (hashed).
        @otp_code : The 'PasswordReset' code already accepted by sp_otp_verify.

    Output:
        + account_id
        + updated_at
        + message
    
    Flow:
        1. User requests a password reset
        2. sp_otp_generate_otpcode is called to generate a 'PasswordReset' OTP and send to user
        3. User submits the OTP and new password
        4. sp_otp_verify is called to verify the OTP
        5. Backend hashes the new password
        6. sp_account_reset_password checks the submitted code is the verified one,
           updates the password, and deletes the used OTP
*/
CREATE OR ALTER PROCEDURE dbo.sp_account_reset_password
    @account_id BIGINT,
    @new_password VARCHAR(255),
    @otp_code NCHAR(6)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

            -- Validate account id
            IF dbo.fn_account_validate_id(@account_id) = 0
                THROW 150000, 'Invalid account ID.', 1;

            -- The caller must present the verified code itself: the account id alone is
            -- guessable and would let a stranger use the window the owner opened
            IF NOT EXISTS (
                SELECT 1
                FROM OTP
                WHERE account_id = @account_id
                    AND purpose = 'PasswordReset'
                    AND otp_code = @otp_code
                    AND verified = 1
                    AND expired_at > GETDATE()
            )
                THROW 150010, 'OTP is not verified.', 1;

            -- Tai khoan bi vo hieu hoa (Disabled) khong duoc reset mat khau
            IF dbo.fn_account_validate_status(@account_id, 'Disabled') = 1
                THROW 150015, 'Account is disabled.', 1;

            -- Update password
            UPDATE Account
            SET
                password_hash = @new_password,
                updated_at = GETDATE()
            WHERE account_id = @account_id;

            IF @@ROWCOUNT = 0
                THROW 150020, 'Failed to reset password.', 1;

            -- Delete used OTP
            DELETE FROM OTP
            WHERE account_id = @account_id
                AND purpose = 'PasswordReset'
                AND verified = 1;

        COMMIT TRANSACTION;

        -- Return message
        SELECT 
            @account_id AS account_id,
            GETDATE() AS updated_at,
            'Password reset successful' AS message;
        
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH

END