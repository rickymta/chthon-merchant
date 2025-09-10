@echo off
REM Chthon Payment Gateway - Docker Environment Management Script for Windows
REM This script helps manage the complete infrastructure for the payment gateway

setlocal EnableDelayedExpansion

REM Check if Docker is running
echo [INFO] Checking Docker status...
docker info >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] Docker is not running. Please start Docker Desktop and try again.
    exit /b 1
)
echo [SUCCESS] Docker is running

REM Function to start all services
if "%1"=="start" (
    echo [INFO] Starting Chthon Payment Gateway infrastructure...
    
    REM Create necessary directories if they don't exist
    if not exist "docker\mysql\init" mkdir "docker\mysql\init"
    if not exist "docker\mongodb\init" mkdir "docker\mongodb\init"
    if not exist "docker\prometheus" mkdir "docker\prometheus"
    if not exist "docker\grafana\dashboards" mkdir "docker\grafana\dashboards"
    if not exist "docker\grafana\datasources" mkdir "docker\grafana\datasources"
    if not exist "docker\logstash\config" mkdir "docker\logstash\config"
    if not exist "docker\logstash\pipeline" mkdir "docker\logstash\pipeline"
    if not exist "docker\clickhouse\init" mkdir "docker\clickhouse\init"
    
    REM Start core infrastructure first
    echo [INFO] Starting core databases and messaging...
    docker-compose up -d mysql mongodb redis kafka zookeeper rabbitmq
    
    REM Wait for databases to be ready
    echo [INFO] Waiting for databases to initialize...
    timeout /t 30 /nobreak >nul
    
    REM Start analytics and monitoring
    echo [INFO] Starting analytics and monitoring stack...
    docker-compose up -d clickhouse elasticsearch logstash kibana prometheus grafana
    
    REM Start additional services
    echo [INFO] Starting additional services...
    docker-compose up -d vault minio jaeger seq
    
    echo [SUCCESS] All services started successfully!
    echo [INFO] Services are initializing in the background...
    
    call :show_service_urls
    goto :eof
)

REM Function to stop all services
if "%1"=="stop" (
    echo [INFO] Stopping all services...
    docker-compose down
    echo [SUCCESS] All services stopped
    goto :eof
)

REM Function to restart all services
if "%1"=="restart" (
    echo [INFO] Restarting all services...
    docker-compose down
    call "%~f0" start
    goto :eof
)

REM Function to show service status
if "%1"=="status" (
    docker-compose ps
    goto :eof
)

REM Function to check service health
if "%1"=="health" (
    echo [INFO] Checking service health...
    
    set "services=mysql mongodb redis kafka rabbitmq elasticsearch prometheus grafana"
    for %%s in (!services!) do (
        docker-compose ps %%s | findstr /C:"Up" >nul
        if !errorlevel! equ 0 (
            echo [SUCCESS] %%s is running
        ) else (
            echo [ERROR] %%s is not running
        )
    )
    goto :eof
)

REM Function to view logs
if "%1"=="logs" (
    if "%2"=="" (
        echo [INFO] Viewing logs for all services...
        docker-compose logs -f
    ) else (
        echo [INFO] Viewing logs for %2...
        docker-compose logs -f %2
    )
    goto :eof
)

REM Function to show service URLs
if "%1"=="urls" (
    call :show_service_urls
    goto :eof
)

REM Function to backup databases
if "%1"=="backup" (
    echo [INFO] Creating database backups...
    
    REM Create backup directory with timestamp
    for /f "tokens=1-3 delims=/ " %%a in ('date /t') do set "currentdate=%%c%%a%%b"
    for /f "tokens=1-2 delims=: " %%a in ('time /t') do set "currenttime=%%a%%b"
    set "BACKUP_DIR=backups\%currentdate%_%currenttime%"
    if not exist "!BACKUP_DIR!" mkdir "!BACKUP_DIR!"
    
    REM Backup MySQL
    echo [INFO] Backing up MySQL...
    docker exec chthon-mysql mysqldump -u root -pChthonAdmin2024! --all-databases > "!BACKUP_DIR!\mysql_backup.sql"
    
    REM Backup MongoDB
    echo [INFO] Backing up MongoDB...
    docker exec chthon-mongodb mongodump --out /tmp/mongodb_backup
    docker cp chthon-mongodb:/tmp/mongodb_backup "!BACKUP_DIR!\"
    
    echo [SUCCESS] Backups created in !BACKUP_DIR!
    goto :eof
)

REM Function to cleanup
if "%1"=="cleanup" (
    set /p confirm="This will remove all containers, networks, and volumes. Are you sure? (y/N): "
    if /i "!confirm!"=="y" (
        echo [INFO] Cleaning up...
        docker-compose down -v --remove-orphans
        docker system prune -f
        echo [SUCCESS] Cleanup completed
    ) else (
        echo [INFO] Cleanup cancelled
    )
    goto :eof
)

REM Show help by default
echo Chthon Payment Gateway - Docker Environment Manager
echo.
echo Usage: %0 [COMMAND]
echo.
echo Commands:
echo   start     Start all services
echo   stop      Stop all services
echo   restart   Restart all services
echo   status    Show service status
echo   health    Check service health
echo   logs      View logs for all services
echo   logs [service]  View logs for specific service
echo   urls      Show service URLs
echo   backup    Backup databases
echo   cleanup   Remove all containers and volumes
echo   help      Show this help message
echo.
echo Examples:
echo   %0 start
echo   %0 logs mysql
echo   %0 health
echo.
goto :eof

:show_service_urls
echo.
echo [SUCCESS] === Chthon Payment Gateway - Service URLs ===
echo.
echo [INFO] 📊 Monitoring ^& Observability:
echo   - Grafana Dashboard:     http://localhost:3000 (admin/ChthonGrafana2024!)
echo   - Prometheus Metrics:    http://localhost:9090
echo   - Kibana Logs:          http://localhost:5601
echo   - Jaeger Tracing:       http://localhost:16686
echo   - Seq Logging:          http://localhost:5341
echo.
echo [INFO] 💾 Databases:
echo   - MySQL:                localhost:3306 (chthon_app/ChthonApp2024!)
echo   - MongoDB:              localhost:27017 (root/ChthonAdmin2024!)
echo   - Redis:                localhost:6379 (password: ChthonRedis2024!)
echo   - ClickHouse:           http://localhost:8123 (chthon/ChthonClick2024!)
echo.
echo [INFO] 📨 Messaging:
echo   - RabbitMQ Management:  http://localhost:15672 (chthon/ChthonRabbit2024!)
echo   - Kafka:                localhost:9092
echo.
echo [INFO] 🔒 Security ^& Storage:
echo   - HashiCorp Vault:      http://localhost:8200 (token: chthon-dev-token-2024)
echo   - MinIO Console:        http://localhost:9001 (chthon/ChthonMinio2024!)
echo.
goto :eof
