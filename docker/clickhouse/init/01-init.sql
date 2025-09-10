-- ClickHouse initialization script for Chthon Payment Gateway Analytics

-- Create the analytics database
CREATE DATABASE IF NOT EXISTS chthon_analytics;

-- Use the analytics database
USE chthon_analytics;

-- Payment Events Table for Real-time Analytics
CREATE TABLE IF NOT EXISTS payment_events (
    event_id String,
    payment_id String,
    merchant_id String,
    event_type String,
    event_timestamp DateTime,
    amount Decimal(15,2),
    currency String,
    status String,
    payment_method String,
    gateway_provider String,
    country_code String,
    region String,
    customer_id String,
    order_id String,
    processing_time_ms UInt32,
    error_code String,
    error_message String,
    metadata String,
    created_at DateTime DEFAULT now()
) ENGINE = MergeTree()
ORDER BY (event_timestamp, merchant_id, payment_id)
PARTITION BY toYYYYMM(event_timestamp)
TTL event_timestamp + INTERVAL 2 YEAR;

-- Transaction Summary Table (Materialized View)
CREATE MATERIALIZED VIEW IF NOT EXISTS daily_payment_summary
ENGINE = SummingMergeTree()
ORDER BY (date, merchant_id, currency, status)
AS SELECT
    toDate(event_timestamp) as date,
    merchant_id,
    currency,
    status,
    count() as transaction_count,
    sum(amount) as total_amount,
    avg(amount) as avg_amount,
    avg(processing_time_ms) as avg_processing_time
FROM payment_events
WHERE event_type = 'payment_completed'
GROUP BY date, merchant_id, currency, status;

-- Merchant Performance Table
CREATE TABLE IF NOT EXISTS merchant_performance (
    merchant_id String,
    date Date,
    total_transactions UInt64,
    successful_transactions UInt64,
    failed_transactions UInt64,
    total_volume Decimal(15,2),
    currency String,
    avg_processing_time Float64,
    success_rate Float64,
    created_at DateTime DEFAULT now()
) ENGINE = ReplacingMergeTree()
ORDER BY (merchant_id, date, currency)
PARTITION BY toYYYYMM(date);

-- Fraud Detection Events
CREATE TABLE IF NOT EXISTS fraud_events (
    event_id String,
    payment_id String,
    merchant_id String,
    rule_id String,
    rule_name String,
    risk_score Float64,
    action String,
    event_timestamp DateTime,
    customer_fingerprint String,
    ip_address String,
    user_agent String,
    metadata String,
    created_at DateTime DEFAULT now()
) ENGINE = MergeTree()
ORDER BY (event_timestamp, merchant_id, risk_score)
PARTITION BY toYYYYMM(event_timestamp)
TTL event_timestamp + INTERVAL 1 YEAR;

-- Settlement Events for Financial Reporting
CREATE TABLE IF NOT EXISTS settlement_events (
    settlement_id String,
    merchant_id String,
    settlement_date Date,
    currency String,
    gross_amount Decimal(15,2),
    fee_amount Decimal(15,2),
    net_amount Decimal(15,2),
    transaction_count UInt32,
    status String,
    created_at DateTime DEFAULT now()
) ENGINE = MergeTree()
ORDER BY (settlement_date, merchant_id)
PARTITION BY toYYYYMM(settlement_date);

-- Dispute Events
CREATE TABLE IF NOT EXISTS dispute_events (
    dispute_id String,
    payment_id String,
    merchant_id String,
    dispute_type String,
    amount Decimal(15,2),
    currency String,
    status String,
    reason_code String,
    created_date Date,
    due_date Date,
    resolved_date Date,
    liability String,
    created_at DateTime DEFAULT now()
) ENGINE = MergeTree()
ORDER BY (created_date, merchant_id)
PARTITION BY toYYYYMM(created_date);

-- Insert sample data for testing
INSERT INTO payment_events VALUES
    ('evt_001', 'pay_001', 'merchant_001', 'payment_created', now() - INTERVAL 1 HOUR, 100.00, 'USD', 'pending', 'card', 'stripe', 'US', 'north_america', 'cust_001', 'ord_001', 150, '', '', '{}', now()),
    ('evt_002', 'pay_001', 'merchant_001', 'payment_completed', now() - INTERVAL 50 MINUTE, 100.00, 'USD', 'succeeded', 'card', 'stripe', 'US', 'north_america', 'cust_001', 'ord_001', 280, '', '', '{}', now()),
    ('evt_003', 'pay_002', 'merchant_002', 'payment_created', now() - INTERVAL 30 MINUTE, 250.50, 'EUR', 'pending', 'bank_transfer', 'adyen', 'DE', 'europe', 'cust_002', 'ord_002', 200, '', '', '{}', now());

SELECT 'ClickHouse Analytics Database initialized successfully' as message;
