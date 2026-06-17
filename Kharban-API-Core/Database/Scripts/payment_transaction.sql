-- Kharban payment_transaction table
-- Stores every Tap Payments charge initiated from the mobile apps.
-- Run once against the Kharban database before using the payment endpoints.

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'payment_transaction')
BEGIN
    CREATE TABLE payment_transaction
    (
        id                BIGINT IDENTITY(1,1) PRIMARY KEY,
        charge_id         NVARCHAR(100) NULL,        -- Tap charge id (chrg_xxx)
        booking_id        NVARCHAR(100) NULL,
        user_id           NVARCHAR(100) NULL,
        amount            DECIMAL(18,3) NOT NULL DEFAULT 0,
        currency          NVARCHAR(10)  NULL,
        status            NVARCHAR(40)  NULL,        -- INITIATED/PENDING/CAPTURED/FAILED/REFUNDED
        payment_type      NVARCHAR(40)  NULL,        -- PLATFORM_FEE/BOOKING_PAYMENT
        gateway_reference NVARCHAR(100) NULL,
        tap_reference     NVARCHAR(100) NULL,        -- our transaction reference
        redirect_url      NVARCHAR(1000) NULL,
        raw_response      NVARCHAR(MAX) NULL,
        created_date      DATETIME NOT NULL DEFAULT GETUTCDATE(),
        updated_date      DATETIME NOT NULL DEFAULT GETUTCDATE()
    );

    CREATE INDEX IX_payment_transaction_charge_id ON payment_transaction (charge_id);
    CREATE INDEX IX_payment_transaction_booking_id ON payment_transaction (booking_id);
END
GO
