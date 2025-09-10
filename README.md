# 🏛️ Chthon Payment Gateway

> **Elder God-level Payment Processing System**
> 
> A comprehensive, enterprise-grade payment gateway built with .NET 8, implementing Domain-Driven Design (DDD), Command Query Responsibility Segregation (CQRS), and Event Sourcing patterns across 15 specialized microservices.

## 🌟 Features

### 🏗️ Architecture Highlights
- **15 Microservices** with clear boundaries and responsibilities
- **Domain-Driven Design (DDD)** with rich domain models and business logic encapsulation
- **CQRS Pattern** with separate read/write models for optimal performance
- **Event Sourcing** for complete audit trails and temporal queries
- **Saga Pattern** for distributed transaction management
- **API Gateway** with rate limiting, authentication, and request routing

### 💳 Core Payment Features
- **Multi-Gateway Support**: Stripe, PayPal, Adyen, Square, and more
- **Multiple Payment Methods**: Cards, Bank Transfers, Digital Wallets, Cryptocurrencies
- **Real-time Processing**: Sub-second transaction processing with 99.99% uptime
- **Advanced Risk Management**: ML-powered fraud detection and prevention
- **PCI DSS Compliance**: Enterprise-grade security and compliance controls
- **Multi-Currency Support**: 150+ currencies with real-time exchange rates

### 🔧 Technical Stack
- **.NET 8** with C# 12 features
- **Entity Framework Core** for relational data persistence
- **MongoDB** for document storage and read models
- **Apache Kafka/RabbitMQ** for event streaming and messaging
- **Redis** for caching and session management
- **Docker & Kubernetes** for containerization and orchestration

## 🚀 Quick Start

### Prerequisites

1. **Docker Desktop** (4.20+)
   ```bash
   # Windows: Download from https://www.docker.com/products/docker-desktop/
   # macOS: brew install --cask docker
   # Linux: Install via package manager
   ```

2. **.NET 8 SDK** (8.0+)
   ```bash
   # Download from https://dotnet.microsoft.com/download/dotnet/8.0
   dotnet --version  # Verify installation
   ```

3. **Git** for version control
   ```bash
   git --version  # Verify installation
   ```

### 🐳 Infrastructure Setup

#### Option 1: Automated Setup (Recommended)

**Windows:**
```cmd
# Clone the repository
git clone https://github.com/your-org/chthon-payment-gateway.git
cd chthon-payment-gateway

# Start all infrastructure services
docker-manager.bat start

# Check service health
docker-manager.bat health
```

**Linux/macOS:**
```bash
# Clone the repository
git clone https://github.com/your-org/chthon-payment-gateway.git
cd chthon-payment-gateway

# Make the script executable
chmod +x docker-manager.sh

# Start all infrastructure services
./docker-manager.sh start

# Check service health
./docker-manager.sh health
```

#### Option 2: Manual Docker Compose

```bash
# Start core databases first
docker-compose up -d mysql mongodb redis

# Wait for databases to initialize (30 seconds)
sleep 30

# Start messaging and analytics
docker-compose up -d kafka rabbitmq clickhouse

# Start monitoring stack
docker-compose up -d prometheus grafana elasticsearch kibana

# Start additional services
docker-compose up -d vault minio jaeger seq
```

### 🎯 Service URLs

After starting the infrastructure, the following services will be available:

| Service | URL | Credentials |
|---------|-----|-------------|
| 📊 **Grafana Dashboard** | http://localhost:3000 | admin/ChthonGrafana2024! |
| 📈 **Prometheus Metrics** | http://localhost:9090 | - |
| 🔍 **Kibana Logs** | http://localhost:5601 | - |
| 🕵️ **Jaeger Tracing** | http://localhost:16686 | - |
| 📝 **Seq Logging** | http://localhost:5341 | - |
| 🐰 **RabbitMQ Management** | http://localhost:15672 | chthon/ChthonRabbit2024! |
| 🔒 **Vault UI** | http://localhost:8200 | Token: chthon-dev-token-2024 |
| 💾 **MinIO Console** | http://localhost:9001 | chthon/ChthonMinio2024! |

### Database Connections

| Database | Connection String | Purpose |
|----------|-------------------|---------|
| **MySQL** | `Server=localhost;Port=3306;Database=chthon_payment_gateway;Uid=chthon_app;Pwd=ChthonApp2024!;` | CQRS Write Store |
| **MongoDB** | `mongodb://chthon_read:ChthonRead2024!@localhost:27017/chthon_payment_gateway_read` | CQRS Read Store |
| **Redis** | `localhost:6379,password=ChthonRedis2024!` | Cache & Sessions |
| **ClickHouse** | `Host=localhost;Port=8123;Username=chthon;Password=ChthonClick2024!;Database=chthon_analytics` | Analytics Store |

## 🏗️ Architecture Overview

### 📋 Microservices Catalog

| Service | Port | Responsibility |
|---------|------|----------------|
| **🌐 API Gateway** | 5000 | Request routing, authentication, rate limiting |
| **🏪 Merchant Service** | 5001 | Merchant onboarding, KYC, configuration |
| **📦 Order Service** | 5002 | Order lifecycle, inventory, pricing |
| **💰 Payment Service** | 5003 | Payment processing, gateway integration |
| **🛒 Checkout Service** | 5004 | Checkout flow, payment methods, UX |
| **👛 Wallet Service** | 5005 | Digital wallets, balance management |
| **📊 Ledger Service** | 5006 | Double-entry bookkeeping, accounting |
| **💼 Settlement Service** | 5007 | Payout processing, reconciliation |
| **⚖️ Dispute Service** | 5008 | Chargebacks, dispute management |
| **🔔 Notification Service** | 5009 | Email, SMS, webhooks, push notifications |
| **📈 Analytics Service** | 5010 | Business intelligence, reporting |
| **🔍 Audit Service** | 5011 | Compliance tracking, audit trails |
| **🛡️ Risk Service** | 5012 | Fraud detection, risk scoring |
| **📋 Reporting Service** | 5013 | Financial reports, dashboards |
| **✅ Compliance Service** | 5014 | KYC/AML, regulatory compliance |

### 🎨 Domain Models

#### 🏪 Merchant Aggregate
- **Merchant Entity**: Business information, risk profile, settings
- **Payment Methods**: Supported payment options and configurations
- **Webhooks**: Event notification endpoints
- **KYC Documents**: Identity verification and compliance data

#### 📦 Order Aggregate  
- **Order Entity**: Order lifecycle, items, totals, status
- **Order Items**: Product details, quantities, pricing
- **Customer Info**: Billing, shipping, contact details
- **Payment Sessions**: Links to payment processing

#### 💰 Payment Aggregate
- **Payment Entity**: Transaction details, amounts, status
- **Payment Methods**: Card, bank, wallet payment instruments  
- **Gateway Responses**: Provider-specific response data
- **Refunds**: Partial and full refund handling

### 🔄 Event Flow

```mermaid
sequenceDiagram
    participant C as Customer
    participant G as API Gateway
    participant O as Order Service
    participant P as Payment Service
    participant R as Risk Service
    participant N as Notification Service

    C->>G: Create Order
    G->>O: Process Order
    O->>P: Initialize Payment
    P->>R: Risk Assessment
    R-->>P: Risk Score
    P->>P: Process Payment
    P->>N: Send Confirmation
    N-->>C: Payment Success
```

## 🛠️ Development

### 🏃‍♂️ Running Individual Services

```bash
# Navigate to a specific service
cd src/Services/MerchantService

# Restore dependencies
dotnet restore

# Run the service
dotnet run

# Or with hot reload
dotnet watch run
```

### 🧪 Running Tests

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run specific test project
dotnet test tests/MerchantService.Tests
```

### 📊 Database Migrations

```bash
# Add migration (from service directory)
dotnet ef migrations add InitialCreate

# Update database
dotnet ef database update

# Generate SQL script
dotnet ef migrations script
```

### 🐛 Debugging

#### Using Docker Logs
```bash
# View all service logs
docker-manager.bat logs

# View specific service logs
docker-manager.bat logs mysql
docker-manager.bat logs kafka
```

#### Using Application Logs
- **Seq**: http://localhost:5341 for structured application logs
- **Kibana**: http://localhost:5601 for centralized log analysis
- **Grafana**: http://localhost:3000 for metrics and dashboards

## 🔧 Configuration

### 🌍 Environment Variables

Create `.env` files for each environment:

```bash
# .env.development
ASPNETCORE_ENVIRONMENT=Development
MYSQL_CONNECTION_STRING=Server=localhost;Port=3306;Database=chthon_payment_gateway;Uid=chthon_app;Pwd=ChthonApp2024!;
MONGODB_CONNECTION_STRING=mongodb://chthon_read:ChthonRead2024!@localhost:27017/chthon_payment_gateway_read
REDIS_CONNECTION_STRING=localhost:6379,password=ChthonRedis2024!
KAFKA_BOOTSTRAP_SERVERS=localhost:9092
```

### 🔐 Secrets Management

Using HashiCorp Vault (available at http://localhost:8200):

```bash
# Store API keys securely
vault kv put secret/payment-gateways stripe_secret_key="sk_test_..."
vault kv put secret/payment-gateways paypal_client_secret="..."

# Retrieve in application
vault kv get -field=stripe_secret_key secret/payment-gateways
```

## 📈 Monitoring & Observability

### 📊 Metrics (Prometheus + Grafana)
- **Application Metrics**: Request rates, error rates, response times
- **Business Metrics**: Transaction volumes, success rates, revenue
- **Infrastructure Metrics**: CPU, memory, disk, network usage

### 📝 Logging (ELK Stack + Seq)
- **Structured Logging**: JSON-formatted logs with correlation IDs
- **Centralized Collection**: All services log to Elasticsearch
- **Rich Querying**: Full-text search and filtering in Kibana

### 🕵️ Distributed Tracing (Jaeger)
- **Request Tracing**: End-to-end transaction tracking
- **Performance Analysis**: Bottleneck identification
- **Dependency Mapping**: Service interaction visualization

### 🚨 Alerting
- **Grafana Alerts**: Automated notifications for threshold breaches
- **PagerDuty Integration**: On-call escalation for critical issues
- **Slack Notifications**: Team alerts for important events

## 🚀 Deployment

### 🐳 Docker Deployment

```bash
# Build all services
docker-compose -f docker-compose.prod.yml build

# Deploy to production
docker-compose -f docker-compose.prod.yml up -d
```

### ☸️ Kubernetes Deployment

```bash
# Apply Kubernetes manifests
kubectl apply -f k8s/

# Check deployment status
kubectl get pods -n chthon-payment

# View service logs
kubectl logs -f deployment/merchant-service -n chthon-payment
```

### 🌩️ Cloud Deployment (Azure/AWS)

#### Azure Container Apps
```bash
# Deploy using Azure CLI
az containerapp up --name chthon-payment-gateway --source .
```

#### AWS ECS
```bash
# Deploy using AWS CLI
aws ecs create-service --cluster chthon-cluster --service-name payment-service
```

## 🧪 Testing Strategy

### 🎯 Testing Pyramid

#### Unit Tests (70%)
```bash
# Domain logic tests
dotnet test tests/Domain.Tests

# Service layer tests  
dotnet test tests/Application.Tests
```

#### Integration Tests (20%)
```bash
# API endpoint tests
dotnet test tests/Integration.Tests

# Database integration tests
dotnet test tests/Infrastructure.Tests
```

#### End-to-End Tests (10%)
```bash
# Full payment flow tests
dotnet test tests/E2E.Tests
```

### 🔄 Continuous Integration

```yaml
# GitHub Actions workflow
name: CI/CD Pipeline
on: [push, pull_request]
jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'
      - name: Run Tests
        run: dotnet test --configuration Release
```

## 📖 API Documentation

### 🚪 API Gateway Endpoints

#### Authentication
```http
POST /auth/login
POST /auth/refresh
POST /auth/logout
```

#### Merchants
```http
GET    /api/merchants
POST   /api/merchants
GET    /api/merchants/{id}
PUT    /api/merchants/{id}
DELETE /api/merchants/{id}
```

#### Orders
```http
GET    /api/orders
POST   /api/orders  
GET    /api/orders/{id}
PUT    /api/orders/{id}
DELETE /api/orders/{id}
```

#### Payments
```http
GET    /api/payments
POST   /api/payments
GET    /api/payments/{id}
POST   /api/payments/{id}/refund
POST   /api/payments/{id}/capture
```

### 📋 OpenAPI/Swagger

Each service exposes OpenAPI documentation:
- Merchant Service: http://localhost:5001/swagger
- Order Service: http://localhost:5002/swagger  
- Payment Service: http://localhost:5003/swagger

## 🔒 Security

### 🛡️ Security Measures
- **JWT Authentication**: Stateless authentication with refresh tokens
- **RBAC Authorization**: Role-based access control 
- **API Rate Limiting**: Request throttling and abuse prevention
- **Data Encryption**: AES-256 encryption at rest and TLS 1.3 in transit
- **PCI DSS Compliance**: Secure payment card data handling
- **OWASP Guidelines**: Protection against top 10 web vulnerabilities

### 🔐 Secure Development
- **Secret Management**: HashiCorp Vault for API keys and certificates
- **Dependency Scanning**: Automated vulnerability detection
- **Code Analysis**: Static security analysis with SonarQube
- **Penetration Testing**: Regular security assessments

## 🤝 Contributing

### 📋 Development Workflow
1. **Fork** the repository
2. **Create** a feature branch (`git checkout -b feature/amazing-feature`)
3. **Commit** your changes (`git commit -m 'Add amazing feature'`)
4. **Push** to the branch (`git push origin feature/amazing-feature`)  
5. **Open** a Pull Request

### 📏 Code Standards
- Follow **.NET naming conventions**
- Use **XML documentation** for public APIs
- Maintain **90%+ test coverage**
- Follow **SOLID principles**
- Implement **proper error handling**

### 🔄 Pull Request Process
- Ensure all tests pass
- Update documentation for new features
- Add integration tests for new endpoints
- Request review from 2+ team members
- Squash commits before merging

## 📚 Documentation

### 📖 Additional Resources
- [Architecture Decision Records](docs/adr/)
- [API Reference](docs/api/)
- [Deployment Guide](docs/deployment/)
- [Security Guidelines](docs/security/)
- [Troubleshooting](docs/troubleshooting/)

### 🎓 Learning Resources
- [Domain-Driven Design](docs/patterns/ddd.md)
- [CQRS Implementation](docs/patterns/cqrs.md)
- [Event Sourcing Guide](docs/patterns/event-sourcing.md)
- [Microservices Best Practices](docs/patterns/microservices.md)

## 📞 Support

### 🆘 Getting Help
- **GitHub Issues**: Bug reports and feature requests
- **Discussions**: Technical questions and community support
- **Wiki**: Comprehensive documentation and guides
- **Slack**: Real-time team communication (#chthon-payment)

### 🐛 Reporting Issues
When reporting bugs, please include:
- Operating system and version
- .NET version and runtime
- Steps to reproduce the issue
- Expected vs actual behavior
- Relevant log outputs

## 📄 License

This project is licensed under the **MIT License** - see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- **Clean Architecture** principles by Robert C. Martin
- **Domain-Driven Design** concepts by Eric Evans
- **Microservices Patterns** by Chris Richardson
- **Event Sourcing** guidance by Martin Fowler
- **.NET Community** for excellent libraries and tools

---

<div align="center">

**🏛️ Built with Elder God-level engineering practices 🏛️**

Made with ❤️ by the Chthon Development Team

[🌐 Website](https://chthon-payment.com) • [📧 Contact](mailto:dev@chthon-payment.com) • [📱 Twitter](https://twitter.com/chthon_payment)

</div>
