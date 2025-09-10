#!/bin/bash

# Chthon Payment Gateway - Docker Environment Management Script
# This script helps manage the complete infrastructure for the payment gateway

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Function to print colored output
print_status() {
    echo -e "${BLUE}[INFO]${NC} $1"
}

print_success() {
    echo -e "${GREEN}[SUCCESS]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Function to check if Docker is running
check_docker() {
    print_status "Checking Docker status..."
    if ! docker info >/dev/null 2>&1; then
        print_error "Docker is not running. Please start Docker Desktop and try again."
        exit 1
    fi
    print_success "Docker is running"
}

# Function to check if Docker Compose is available
check_docker_compose() {
    print_status "Checking Docker Compose..."
    if ! command -v docker-compose >/dev/null 2>&1 && ! docker compose version >/dev/null 2>&1; then
        print_error "Docker Compose is not available. Please install Docker Compose."
        exit 1
    fi
    print_success "Docker Compose is available"
}

# Function to start all services
start_services() {
    print_status "Starting Chthon Payment Gateway infrastructure..."
    
    check_docker
    check_docker_compose
    
    # Create necessary directories if they don't exist
    mkdir -p docker/{mysql,mongodb,prometheus,grafana,logstash,clickhouse}/init
    
    # Start core infrastructure first
    print_status "Starting core databases and messaging..."
    docker-compose up -d mysql mongodb redis kafka zookeeper rabbitmq
    
    # Wait for databases to be ready
    print_status "Waiting for databases to initialize..."
    sleep 30
    
    # Start analytics and monitoring
    print_status "Starting analytics and monitoring stack..."
    docker-compose up -d clickhouse elasticsearch logstash kibana prometheus grafana
    
    # Start additional services
    print_status "Starting additional services..."
    docker-compose up -d vault minio jaeger seq
    
    print_success "All services started successfully!"
    print_status "Services are initializing in the background..."
    
    show_service_urls
}

# Function to stop all services
stop_services() {
    print_status "Stopping all services..."
    docker-compose down
    print_success "All services stopped"
}

# Function to restart all services
restart_services() {
    print_status "Restarting all services..."
    stop_services
    start_services
}

# Function to show service URLs
show_service_urls() {
    echo ""
    print_success "=== Chthon Payment Gateway - Service URLs ==="
    echo ""
    print_status "📊 Monitoring & Observability:"
    echo "  - Grafana Dashboard:     http://localhost:3000 (admin/ChthonGrafana2024!)"
    echo "  - Prometheus Metrics:    http://localhost:9090"
    echo "  - Kibana Logs:          http://localhost:5601"
    echo "  - Jaeger Tracing:       http://localhost:16686"
    echo "  - Seq Logging:          http://localhost:5341"
    echo ""
    print_status "💾 Databases:"
    echo "  - MySQL:                localhost:3306 (chthon_app/ChthonApp2024!)"
    echo "  - MongoDB:              localhost:27017 (root/ChthonAdmin2024!)"
    echo "  - Redis:                localhost:6379 (password: ChthonRedis2024!)"
    echo "  - ClickHouse:           http://localhost:8123 (chthon/ChthonClick2024!)"
    echo ""
    print_status "📨 Messaging:"
    echo "  - RabbitMQ Management:  http://localhost:15672 (chthon/ChthonRabbit2024!)"
    echo "  - Kafka:                localhost:9092"
    echo ""
    print_status "🔒 Security & Storage:"
    echo "  - HashiCorp Vault:      http://localhost:8200 (token: chthon-dev-token-2024)"
    echo "  - MinIO Console:        http://localhost:9001 (chthon/ChthonMinio2024!)"
    echo ""
}

# Function to check service health
check_health() {
    print_status "Checking service health..."
    
    services=("mysql" "mongodb" "redis" "kafka" "rabbitmq" "elasticsearch" "prometheus" "grafana")
    
    for service in "${services[@]}"; do
        if docker-compose ps "$service" | grep -q "Up"; then
            print_success "$service is running"
        else
            print_error "$service is not running"
        fi
    done
}

# Function to view logs
view_logs() {
    if [ -n "$1" ]; then
        print_status "Viewing logs for $1..."
        docker-compose logs -f "$1"
    else
        print_status "Viewing logs for all services..."
        docker-compose logs -f
    fi
}

# Function to clean up (remove all containers and volumes)
cleanup() {
    print_warning "This will remove all containers, networks, and volumes. Are you sure? (y/N)"
    read -r response
    if [[ "$response" =~ ^[Yy]$ ]]; then
        print_status "Cleaning up..."
        docker-compose down -v --remove-orphans
        docker system prune -f
        print_success "Cleanup completed"
    else
        print_status "Cleanup cancelled"
    fi
}

# Function to backup databases
backup_databases() {
    print_status "Creating database backups..."
    
    # Create backup directory
    BACKUP_DIR="./backups/$(date +%Y%m%d_%H%M%S)"
    mkdir -p "$BACKUP_DIR"
    
    # Backup MySQL
    print_status "Backing up MySQL..."
    docker exec chthon-mysql mysqldump -u root -pChthonAdmin2024! --all-databases > "$BACKUP_DIR/mysql_backup.sql"
    
    # Backup MongoDB
    print_status "Backing up MongoDB..."
    docker exec chthon-mongodb mongodump --out "/tmp/mongodb_backup"
    docker cp chthon-mongodb:/tmp/mongodb_backup "$BACKUP_DIR/"
    
    print_success "Backups created in $BACKUP_DIR"
}

# Function to show usage
show_help() {
    echo "Chthon Payment Gateway - Docker Environment Manager"
    echo ""
    echo "Usage: $0 [COMMAND]"
    echo ""
    echo "Commands:"
    echo "  start     Start all services"
    echo "  stop      Stop all services"
    echo "  restart   Restart all services"
    echo "  status    Show service status"
    echo "  health    Check service health"
    echo "  logs      View logs for all services"
    echo "  logs [service]  View logs for specific service"
    echo "  urls      Show service URLs"
    echo "  backup    Backup databases"
    echo "  cleanup   Remove all containers and volumes"
    echo "  help      Show this help message"
    echo ""
    echo "Examples:"
    echo "  $0 start"
    echo "  $0 logs mysql"
    echo "  $0 health"
    echo ""
}

# Main script logic
case "${1:-help}" in
    "start")
        start_services
        ;;
    "stop")
        stop_services
        ;;
    "restart")
        restart_services
        ;;
    "status")
        docker-compose ps
        ;;
    "health")
        check_health
        ;;
    "logs")
        view_logs "$2"
        ;;
    "urls")
        show_service_urls
        ;;
    "backup")
        backup_databases
        ;;
    "cleanup")
        cleanup
        ;;
    "help"|"--help"|"-h")
        show_help
        ;;
    *)
        print_error "Unknown command: $1"
        show_help
        exit 1
        ;;
esac
