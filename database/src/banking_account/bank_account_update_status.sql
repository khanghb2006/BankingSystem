USE BankingSystem
GO

/**
    Procedure: sp_bank_account_update_status
    Description: Update the status of a bank account.
    
    Input:
        + @bank_account_id : The unique identifier of the bank account to update (required).
        + @new_status : The new status to set for the bank account (required).

    Output:
        + vw_BankAccountDetails
        + message

    Note :
        + The new status must be a valid status as defined in the system.
*/
CREATE OR ALTER PROCEDURE dbo.sp_bank_account_update_status
    @bank_account_id BIGINT,
    @new_status NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    
    BEGIN TRY
        BEGIN TRANSACTION;
            DECLARE @current_status NVARCHAR(20),
                    @balance DECIMAL(18, 2),
                    @available_balance DECIMAL(18, 2);

            -- UPDLOCK keeps the row unchanged by others until COMMIT
            SELECT @current_status = status,
                   @balance = balance,
                   @available_balance = available_balance
            FROM BankingAccount WITH (UPDLOCK)
            WHERE bank_account_id = @bank_account_id;

            IF @current_status IS NULL
                THROW 340000, 'Bank account does not exist.', 1;

            IF dbo.fn_bank_account_validate_status(@new_status) = 0
                THROW 340010, 'Invalid status.', 1;

            -- Closing is final
            IF @current_status = 'Closed'
                THROW 340030, 'Bank account is already closed.', 1;

            IF @new_status = 'Closed' AND (@balance <> 0 OR @available_balance <> 0)
                THROW 340040, 'Bank account still has a balance.', 1;

            UPDATE BankingAccount
            SET status = @new_status,
                closed_at = CASE WHEN @new_status = 'Closed' THEN GETDATE() END
            WHERE bank_account_id = @bank_account_id;

        COMMIT TRANSACTION;
        -- Return message
        SELECT *,
            'Status updated successfully.' AS message
        FROM vw_BankAccountDetails
        WHERE bank_account_id = @bank_account_id;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
