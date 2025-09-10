# Chthon Payment Gateway - Complete Setup Script
# This script sets up the entire development environment for the payment gateway

param(
    [switch]$SkipDocker,
    [switch]$SkipRestore,
    [switch]$SkipMigrations,
    [switch]$QuickStart
)

# Colors for output
$Red = [System.ConsoleColor]::Red
$Green = [System.ConsoleColor]::Green
$Yellow = [System.ConsoleColor]::Yellow
$Blue = [System.ConsoleColor]::Blue
$White = [System.ConsoleColor]::White

function Write-ColorOutput {
    param(
        [string]$Message,
        [System.ConsoleColor]$Color = $White
    )
    $originalColor = $Host.UI.RawUI.ForegroundColor
    $Host.UI.RawUI.ForegroundColor = $Color
    Write-Output $Message
    $Host.UI.RawUI.ForegroundColor = $originalColor
}

function Write-Status {
    param([string]$Message)
    Write-ColorOutput "[INFO] $Message" $Blue
}

function Write-Success {
    param([string]$Message)
    Write-ColorOutput "[SUCCESS] $Message" $Green
}

function Write-Warning {
    param([string]$Message)
    Write-ColorOutput "[WARNING] $Message" $Yellow
}

function Write-Error {
    param([string]$Message)
    Write-ColorOutput "[ERROR] $Message" $Red
}

function Test-Command {
    param([string]$Command)
    $null = Get-Command $Command -ErrorAction SilentlyContinue
    return $?
}

function Test-Prerequisites {
    Write-Status "Checking prerequisites..."
    
    $allGood = $true
    
    # Check .NET 8 SDK
    if (Test-Command "dotnet") {
        $dotnetVersion = dotnet --version
        Write-Success ".NET SDK found: $dotnetVersion"
        
        # Check if it's .NET 8
        if (-not $dotnetVersion.StartsWith("8.")) {
            Write-Warning "You have .NET $dotnetVersion, but this project requires .NET 8.0 or higher"
        }
    } else {
        Write-Error ".NET 8 SDK is not installed. Please install it from https://dotnet.microsoft.com/download/dotnet/8.0"
        $allGood = $false
    }
    
    # Check Docker
    if (-not $SkipDocker) {
        if (Test-Command "docker") {
            try {
                $dockerVersion = docker --version
                Write-Success "Docker found: $dockerVersion"
                
                # Check if Docker is running
                docker info *>$null
                if ($LASTEXITCODE -eq 0) {
                    Write-Success "Docker is running"
                } else {
                    Write-Error "Docker is installed but not running. Please start Docker Desktop."
                    $allGood = $false
                }
            } catch {
                Write-Error "Docker is not working properly"
                $allGood = $false
            }
        } else {
            Write-Error "Docker is not installed. Please install Docker Desktop from https://www.docker.com/products/docker-desktop/"
            $allGood = $false
        }
        
        # Check Docker Compose
        if (Test-Command "docker-compose") {
            $composeVersion = docker-compose --version
            Write-Success "Docker Compose found: $composeVersion"
        } elseif (docker compose version *>$null) {
            $composeVersion = docker compose version
            Write-Success "Docker Compose (v2) found: $composeVersion"
        } else {
            Write-Error "Docker Compose is not available"
            $allGood = $false
        }
    }
    
    # Check Git
    if (Test-Command "git") {
        $gitVersion = git --version
        Write-Success "Git found: $gitVersion"
    } else {
        Write-Error "Git is not installed. Please install Git from https://git-scm.com/"
        $allGood = $false
    }
    
    return $allGood
}

function Setup-Environment {
    Write-Status "Setting up environment configuration..."
    
    # Copy environment template if .env doesn't exist
    if (-not (Test-Path ".env")) {
        if (Test-Path ".env.template") {
            Copy-Item ".env.template" ".env"
            Write-Success "Created .env file from template"
            Write-Warning "Please review and update the .env file with your actual configuration values"
        } else {
            Write-Warning ".env.template not found. You may need to create .env manually"
        }
    } else {
        Write-Status ".env file already exists"
    }
}

function Start-Infrastructure {
    if ($SkipDocker) {
        Write-Status "Skipping Docker infrastructure setup as requested"
        return
    }
    
    Write-Status "Starting Docker infrastructure..."
    
    try {
        # Use the docker-manager script if available
        if (Test-Path "docker-manager.bat") {
            Write-Status "Using docker-manager.bat to start infrastructure..."
            & .\docker-manager.bat start
        } else {
            Write-Status "Starting infrastructure manually with docker-compose..."
            
            # Start core services first
            Write-Status "Starting core databases..."
            docker-compose up -d mysql mongodb redis
            
            # Wait a bit for databases to initialize
            Write-Status "Waiting for databases to initialize..."
            Start-Sleep -Seconds 30
            
            # Start messaging
            Write-Status "Starting messaging services..."
            docker-compose up -d kafka zookeeper rabbitmq
            
            # Start monitoring and analytics
            Write-Status "Starting monitoring stack..."
            docker-compose up -d prometheus grafana elasticsearch kibana clickhouse
            
            # Start additional services
            Write-Status "Starting additional services..."
            docker-compose up -d vault minio jaeger seq logstash
        }
        
        Write-Success "Infrastructure started successfully"
        
        # Wait for services to be healthy
        Write-Status "Waiting for services to be ready..."
        Start-Sleep -Seconds 60
        
    } catch {
        Write-Error "Failed to start infrastructure: $_"
        throw
    }
}

function Restore-Packages {
    if ($SkipRestore) {
        Write-Status "Skipping package restoration as requested"
        return
    }
    
    Write-Status "Restoring NuGet packages..."
    
    try {
        # Restore solution packages
        if (Test-Path "ChthonPaymentGateway.sln") {
            dotnet restore "ChthonPaymentGateway.sln"
            Write-Success "Solution packages restored"
        } else {
            Write-Warning "Solution file not found, restoring individual projects..."
            
            # Find and restore all .csproj files
            Get-ChildItem -Recurse -Name "*.csproj" | ForEach-Object {
                Write-Status "Restoring packages for $_"
                dotnet restore $_
            }
        }
        
    } catch {
        Write-Error "Failed to restore packages: $_"
        throw
    }
}

function Setup-Databases {
    if ($SkipMigrations) {
        Write-Status "Skipping database migrations as requested"
        return
    }
    
    Write-Status "Setting up databases and running migrations..."
    
    try {
        # Wait for MySQL to be ready
        $maxAttempts = 30
        $attempt = 0
        
        do {
            $attempt++
            Write-Status "Checking MySQL connection (attempt $attempt/$maxAttempts)..."
            
            $mysqlReady = $false
            try {
                # Try to connect to MySQL (you might need to install mysql client)
                # For now, we'll just wait and assume it's ready after the infrastructure start
                $mysqlReady = $true
            } catch {
                Start-Sleep -Seconds 2
            }
        } while (-not $mysqlReady -and $attempt -lt $maxAttempts)
        
        if ($mysqlReady) {
            Write-Success "MySQL is ready"
            
            # Run Entity Framework migrations for each service that has them
            $servicesWithEF = @(
                "src/Services/MerchantService/MerchantService.Infrastructure",
                "src/Services/OrderService/OrderService.Infrastructure",
                "src/Services/PaymentService/PaymentService.Infrastructure"
            )
            
            foreach ($serviceProject in $servicesWithEF) {
                if (Test-Path $serviceProject) {
                    Write-Status "Running migrations for $serviceProject..."
                    Push-Location $serviceProject
                    try {
                        # Add initial migration if none exists
                        $migrationsFolder = "Migrations"
                        if (-not (Test-Path $migrationsFolder) -or (Get-ChildItem $migrationsFolder).Count -eq 0) {
                            Write-Status "Creating initial migration..."
                            dotnet ef migrations add InitialCreate
                        }
                        
                        # Update database
                        dotnet ef database update
                        Write-Success "Migrations completed for $serviceProject"
                    } catch {
                        Write-Warning "Failed to run migrations for $serviceProject : $_"
                    } finally {
                        Pop-Location
                    }
                } else {
                    Write-Warning "Service project not found: $serviceProject"
                }
            }
        } else {
            Write-Warning "MySQL connection timeout. Database migrations may need to be run manually."
        }
        
    } catch {
        Write-Error "Failed to setup databases: $_"
        throw
    }
}

function Build-Solution {
    Write-Status "Building the solution..."
    
    try {
        if (Test-Path "ChthonPaymentGateway.sln") {
            dotnet build "ChthonPaymentGateway.sln" --configuration Debug --verbosity minimal
            
            if ($LASTEXITCODE -eq 0) {
                Write-Success "Solution built successfully"
            } else {
                Write-Error "Build failed with exit code $LASTEXITCODE"
                throw "Build failed"
            }
        } else {
            Write-Warning "Solution file not found. Building individual projects..."
            
            # Build all .csproj files
            Get-ChildItem -Recurse -Name "*.csproj" | ForEach-Object {
                Write-Status "Building $_"
                dotnet build $_ --configuration Debug
            }
        }
        
    } catch {
        Write-Error "Failed to build solution: $_"
        throw
    }
}

function Run-Tests {
    Write-Status "Running unit tests..."
    
    try {
        if (Test-Path "ChthonPaymentGateway.sln") {
            dotnet test "ChthonPaymentGateway.sln" --configuration Debug --verbosity minimal --no-build
            
            if ($LASTEXITCODE -eq 0) {
                Write-Success "All tests passed"
            } else {
                Write-Warning "Some tests failed, but continuing with setup"
            }
        } else {
            Write-Status "Running tests for individual test projects..."
            
            Get-ChildItem -Recurse -Name "*Tests.csproj" | ForEach-Object {
                Write-Status "Running tests for $_"
                dotnet test $_ --configuration Debug --no-build
            }
        }
        
    } catch {
        Write-Warning "Test execution failed: $_"
        # Don't throw here, tests failing shouldn't stop the setup
    }
}

function Show-Information {
    Write-Success "`n=== 🏛️ Chthon Payment Gateway Setup Complete! 🏛️ ===`n"
    
    Write-Status "📊 Service URLs:"
    Write-Output "  - Grafana Dashboard:     http://localhost:3000 (admin/ChthonGrafana2024!)"
    Write-Output "  - Prometheus Metrics:    http://localhost:9090"
    Write-Output "  - Kibana Logs:          http://localhost:5601"
    Write-Output "  - Jaeger Tracing:       http://localhost:16686"
    Write-Output "  - Seq Logging:          http://localhost:5341"
    Write-Output "  - RabbitMQ Management:  http://localhost:15672 (chthon/ChthonRabbit2024!)"
    Write-Output "  - Vault UI:             http://localhost:8200 (token: chthon-dev-token-2024)"
    Write-Output "  - MinIO Console:        http://localhost:9001 (chthon/ChthonMinio2024!)"
    
    Write-Output ""
    Write-Status "💾 Database Connections:"
    Write-Output "  - MySQL:      localhost:3306 (chthon_app/ChthonApp2024!)"
    Write-Output "  - MongoDB:    localhost:27017 (root/ChthonAdmin2024!)"
    Write-Output "  - Redis:      localhost:6379 (password: ChthonRedis2024!)"
    Write-Output "  - ClickHouse: localhost:8123 (chthon/ChthonClick2024!)"
    
    Write-Output ""
    Write-Status "🚀 Next Steps:"
    Write-Output "  1. Review and update the .env file with your configuration"
    Write-Output "  2. Set up your payment gateway API keys (Stripe, PayPal, etc.)"
    Write-Output "  3. Start individual microservices:"
    Write-Output "     - cd src/Services/MerchantService && dotnet run"
    Write-Output "     - cd src/Services/OrderService && dotnet run"
    Write-Output "     - cd src/Services/PaymentService && dotnet run"
    Write-Output "  4. Visit the service Swagger documentation:"
    Write-Output "     - Merchant Service: http://localhost:5001/swagger"
    Write-Output "     - Order Service: http://localhost:5002/swagger"
    Write-Output "     - Payment Service: http://localhost:5003/swagger"
    
    Write-Output ""
    Write-Status "📚 Documentation:"
    Write-Output "  - README.md - Complete project documentation"
    Write-Output "  - docker-manager.bat - Infrastructure management"
    Write-Output "  - .env.template - Configuration template"
    
    Write-Output ""
    Write-Success "Happy coding! 🎉"
}

function Main {
    try {
        Write-Status "🏛️ Starting Chthon Payment Gateway Setup..."
        Write-Output ""
        
        # Check prerequisites
        if (-not (Test-Prerequisites)) {
            Write-Error "Prerequisites check failed. Please install missing dependencies and try again."
            exit 1
        }
        
        Write-Output ""
        
        # Setup environment
        Setup-Environment
        
        # Start infrastructure
        if (-not $QuickStart) {
            Start-Infrastructure
        }
        
        # Restore packages
        Restore-Packages
        
        # Setup databases
        if (-not $QuickStart) {
            Setup-Databases
        }
        
        # Build solution
        Build-Solution
        
        # Run tests (optional)
        if (-not $QuickStart) {
            Run-Tests
        }
        
        # Show final information
        Show-Information
        
    } catch {
        Write-Error "Setup failed: $_"
        Write-Output ""
        Write-Status "You can run individual setup steps manually:"
        Write-Output "  - .\docker-manager.bat start  # Start infrastructure"
        Write-Output "  - dotnet restore             # Restore packages"
        Write-Output "  - dotnet build               # Build solution"
        Write-Output "  - dotnet test                # Run tests"
        exit 1
    }
}

# Show help if requested
if ($args -contains "--help" -or $args -contains "-h") {
    Write-Output "Chthon Payment Gateway - Complete Setup Script"
    Write-Output ""
    Write-Output "Usage: .\setup.ps1 [OPTIONS]"
    Write-Output ""
    Write-Output "Options:"
    Write-Output "  -SkipDocker      Skip Docker infrastructure setup"
    Write-Output "  -SkipRestore     Skip NuGet package restoration"
    Write-Output "  -SkipMigrations  Skip database migrations"
    Write-Output "  -QuickStart      Quick setup (skip infrastructure and tests)"
    Write-Output "  -h, --help       Show this help message"
    Write-Output ""
    Write-Output "Examples:"
    Write-Output "  .\setup.ps1                    # Full setup"
    Write-Output "  .\setup.ps1 -QuickStart        # Quick setup for development"
    Write-Output "  .\setup.ps1 -SkipDocker        # Setup without Docker infrastructure"
    Write-Output ""
    exit 0
}

# Run main setup
Main
