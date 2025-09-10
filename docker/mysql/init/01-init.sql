-- Database initialization script for Chthon Payment Gateway
-- This script creates the necessary database and user for the application

CREATE DATABASE IF NOT EXISTS chthon_payment_gateway 
    CHARACTER SET utf8mb4 
    COLLATE utf8mb4_unicode_ci;

-- Create application user if not exists
CREATE USER IF NOT EXISTS 'chthon_app'@'%' IDENTIFIED BY 'ChthonApp2024!';

-- Grant privileges to the application user
GRANT SELECT, INSERT, UPDATE, DELETE ON chthon_payment_gateway.* TO 'chthon_app'@'%';
GRANT CREATE, ALTER, INDEX, DROP ON chthon_payment_gateway.* TO 'chthon_app'@'%';

-- Flush privileges
FLUSH PRIVILEGES;

-- Use the application database
USE chthon_payment_gateway;

-- Create a test table to verify connection
CREATE TABLE IF NOT EXISTS health_check (
    id INT AUTO_INCREMENT PRIMARY KEY,
    check_time TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    status VARCHAR(50) DEFAULT 'OK'
);

-- Insert test data
INSERT INTO health_check (status) VALUES ('Database Initialized');

-- Create indexes for better performance
-- These will be used by Entity Framework migrations
-- But we create some basic ones for immediate use

-- Show current database info
SELECT 
    'Database initialized successfully' as message,
    DATABASE() as current_database,
    USER() as current_user,
    NOW() as initialization_time;
