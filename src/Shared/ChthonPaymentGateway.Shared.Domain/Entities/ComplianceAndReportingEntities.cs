using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;

namespace ChthonPaymentGateway.Shared.Domain.Entities;

// ============================================================================
// COMPLIANCE AND RISK ENTITIES
// ============================================================================

public class ComplianceCheck : BaseEntity
{
    public string CheckId { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty; // "merchant", "transaction", "user"
    public string EntityId { get; private set; } = string.Empty;
    public string CheckType { get; private set; } = string.Empty; // "kyc", "aml", "sanctions", "pep"
    public string Status { get; private set; } = string.Empty; // "pending", "passed", "failed", "manual_review"
    public RiskLevel RiskLevel { get; private set; }
    public string? Result { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CheckedAt { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? ReviewedBy { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public string Provider { get; private set; } = string.Empty; // "internal", "jumio", "onfido", "chainalysis"
    public string? ExternalReferenceId { get; private set; }
    public Dictionary<string, string> CheckData { get; private set; } = new();
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private ComplianceCheck() { } // For EF Core

    public ComplianceCheck(
        string entityType,
        string entityId,
        string checkType,
        string provider,
        RiskLevel riskLevel = RiskLevel.Medium,
        DateTime? expiresAt = null,
        Dictionary<string, string>? checkData = null,
        Dictionary<string, string>? metadata = null)
    {
        CheckId = GenerateCheckId();
        EntityType = entityType;
        EntityId = entityId;
        CheckType = checkType;
        Provider = provider;
        Status = "pending";
        RiskLevel = riskLevel;
        CheckedAt = DateTime.UtcNow;
        ExpiresAt = expiresAt ?? DateTime.UtcNow.AddDays(90); // Default 90 days validity
        CheckData = checkData ?? new Dictionary<string, string>();
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void UpdateResult(string status, string? result = null, string? reason = null, string? externalReferenceId = null)
    {
        Status = status;
        Result = result;
        Reason = reason;
        ExternalReferenceId = externalReferenceId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Review(string reviewedBy, string status, string? reason = null)
    {
        Status = status;
        Reason = reason;
        ReviewedBy = reviewedBy;
        ReviewedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsExpired() => DateTime.UtcNow > ExpiresAt;

    public bool IsPassed() => Status == "passed";

    private static string GenerateCheckId() => $"chk_{Guid.NewGuid():N}";
}

public class RiskAssessment : BaseEntity
{
    public string AssessmentId { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty; // "transaction", "merchant", "user", "payment"
    public string EntityId { get; private set; } = string.Empty;
    public RiskLevel OverallRiskLevel { get; private set; }
    public decimal RiskScore { get; private set; } // 0-100
    public string Status { get; private set; } = string.Empty; // "completed", "pending", "manual_review"
    public string? Decision { get; private set; } // "approve", "decline", "review", "monitor"
    public string? DecisionReason { get; private set; }
    public DateTime AssessedAt { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? ReviewedBy { get; private set; }
    public List<RiskFactor> RiskFactors { get; private set; } = new();
    public Dictionary<string, string> AssessmentData { get; private set; } = new();
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private RiskAssessment() { } // For EF Core

    public RiskAssessment(
        string entityType,
        string entityId,
        Dictionary<string, string>? assessmentData = null,
        Dictionary<string, string>? metadata = null)
    {
        AssessmentId = GenerateAssessmentId();
        EntityType = entityType;
        EntityId = entityId;
        Status = "pending";
        AssessedAt = DateTime.UtcNow;
        RiskScore = 0;
        OverallRiskLevel = RiskLevel.Low;
        AssessmentData = assessmentData ?? new Dictionary<string, string>();
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void AddRiskFactor(string factor, decimal weight, RiskLevel level, string? reason = null)
    {
        var riskFactor = new RiskFactor(Id, factor, weight, level, reason);
        RiskFactors.Add(riskFactor);
        CalculateRiskScore();
    }

    public void CompleteAssessment(string decision, string? reason = null)
    {
        Status = "completed";
        Decision = decision;
        DecisionReason = reason;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Review(string reviewedBy, string decision, string? reason = null)
    {
        Decision = decision;
        DecisionReason = reason;
        ReviewedBy = reviewedBy;
        ReviewedAt = DateTime.UtcNow;
        Status = "completed";
        UpdatedAt = DateTime.UtcNow;
    }

    private void CalculateRiskScore()
    {
        if (!RiskFactors.Any()) return;

        var totalWeight = RiskFactors.Sum(f => f.Weight);
        var weightedScore = RiskFactors.Sum(f => f.Weight * (int)f.RiskLevel * 25); // 25 points per risk level

        RiskScore = totalWeight > 0 ? weightedScore / totalWeight : 0;
        
        OverallRiskLevel = RiskScore switch
        {
            >= 75 => RiskLevel.Critical,
            >= 50 => RiskLevel.High,
            >= 25 => RiskLevel.Medium,
            _ => RiskLevel.Low
        };
    }

    private static string GenerateAssessmentId() => $"rsk_{Guid.NewGuid():N}";
}

public class RiskFactor : BaseEntity
{
    public Guid RiskAssessmentId { get; private set; }
    public string Factor { get; private set; } = string.Empty;
    public decimal Weight { get; private set; }
    public RiskLevel RiskLevel { get; private set; }
    public string? Reason { get; private set; }

    private RiskFactor() { } // For EF Core

    public RiskFactor(Guid riskAssessmentId, string factor, decimal weight, RiskLevel riskLevel, string? reason = null)
    {
        RiskAssessmentId = riskAssessmentId;
        Factor = factor;
        Weight = weight;
        RiskLevel = riskLevel;
        Reason = reason;
    }
}

public class RiskRule : BaseEntity
{
    public string RuleId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty; // "transaction", "merchant", "user"
    public string Condition { get; private set; } = string.Empty; // JSON rule condition
    public string Action { get; private set; } = string.Empty; // "block", "review", "monitor", "flag"
    public RiskLevel TriggerLevel { get; private set; }
    public decimal Weight { get; private set; }
    public bool IsActive { get; private set; }
    public int Priority { get; private set; }
    public DateTime? ValidFrom { get; private set; }
    public DateTime? ValidTo { get; private set; }
    public Dictionary<string, string> Parameters { get; private set; } = new();
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private RiskRule() { } // For EF Core

    public RiskRule(
        string name,
        string description,
        string entityType,
        string condition,
        string action,
        RiskLevel triggerLevel,
        decimal weight,
        int priority = 100,
        DateTime? validFrom = null,
        DateTime? validTo = null,
        Dictionary<string, string>? parameters = null,
        Dictionary<string, string>? metadata = null)
    {
        RuleId = GenerateRuleId();
        Name = name;
        Description = description;
        EntityType = entityType;
        Condition = condition;
        Action = action;
        TriggerLevel = triggerLevel;
        Weight = weight;
        Priority = priority;
        IsActive = true;
        ValidFrom = validFrom;
        ValidTo = validTo;
        Parameters = parameters ?? new Dictionary<string, string>();
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    public bool IsValid()
    {
        var now = DateTime.UtcNow;
        return IsActive && 
               (ValidFrom == null || ValidFrom <= now) && 
               (ValidTo == null || ValidTo >= now);
    }

    private static string GenerateRuleId() => $"rule_{Guid.NewGuid():N}";
}

// ============================================================================
// NOTIFICATION ENTITIES
// ============================================================================

public class NotificationTemplate : BaseEntity
{
    public string TemplateId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string EventType { get; private set; } = string.Empty; // "payment_success", "payment_failed", etc.
    public string Channel { get; private set; } = string.Empty; // "email", "sms", "webhook", "push"
    public string Subject { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public string Language { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public string? FromAddress { get; private set; }
    public string? FromName { get; private set; }
    public List<string> DefaultRecipients { get; private set; } = new();
    public Dictionary<string, string> Variables { get; private set; } = new();
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private NotificationTemplate() { } // For EF Core

    public NotificationTemplate(
        string name,
        string eventType,
        string channel,
        string subject,
        string body,
        string language = "en",
        string? fromAddress = null,
        string? fromName = null,
        List<string>? defaultRecipients = null,
        Dictionary<string, string>? variables = null,
        Dictionary<string, string>? metadata = null)
    {
        TemplateId = GenerateTemplateId();
        Name = name;
        EventType = eventType;
        Channel = channel;
        Subject = subject;
        Body = body;
        Language = language;
        FromAddress = fromAddress;
        FromName = fromName;
        IsActive = true;
        DefaultRecipients = defaultRecipients ?? new List<string>();
        Variables = variables ?? new Dictionary<string, string>();
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void UpdateContent(string subject, string body)
    {
        Subject = subject;
        Body = body;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    private static string GenerateTemplateId() => $"tpl_{Guid.NewGuid():N}";
}

// ============================================================================
// REPORTING ENTITIES
// ============================================================================

public class ReportDefinition : BaseEntity
{
    public string ReportId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty; // "financial", "operational", "compliance"
    public string DataSource { get; private set; } = string.Empty;
    public string QueryDefinition { get; private set; } = string.Empty; // JSON query structure
    public string OutputFormat { get; private set; } = string.Empty; // "json", "csv", "pdf", "xlsx"
    public bool IsActive { get; private set; }
    public string? Schedule { get; private set; } // Cron expression for scheduled reports
    public List<string> Recipients { get; private set; } = new();
    public Dictionary<string, string> Parameters { get; private set; } = new();
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private ReportDefinition() { } // For EF Core

    public ReportDefinition(
        string name,
        string description,
        string category,
        string dataSource,
        string queryDefinition,
        string outputFormat = "json",
        string? schedule = null,
        List<string>? recipients = null,
        Dictionary<string, string>? parameters = null,
        Dictionary<string, string>? metadata = null)
    {
        ReportId = GenerateReportId();
        Name = name;
        Description = description;
        Category = category;
        DataSource = dataSource;
        QueryDefinition = queryDefinition;
        OutputFormat = outputFormat;
        Schedule = schedule;
        IsActive = true;
        Recipients = recipients ?? new List<string>();
        Parameters = parameters ?? new Dictionary<string, string>();
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    private static string GenerateReportId() => $"rpt_{Guid.NewGuid():N}";
}

public class CustomMetric : BaseEntity
{
    public string MetricId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string MetricType { get; private set; } = string.Empty; // "counter", "gauge", "histogram"
    public string Unit { get; private set; } = string.Empty;
    public decimal Value { get; private set; }
    public DateTime Timestamp { get; private set; }
    public string Source { get; private set; } = string.Empty;
    public Dictionary<string, string> Labels { get; private set; } = new();
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private CustomMetric() { } // For EF Core

    public CustomMetric(
        string name,
        string description,
        string metricType,
        decimal value,
        string unit = "",
        string source = "system",
        Dictionary<string, string>? labels = null,
        Dictionary<string, string>? metadata = null)
    {
        MetricId = GenerateMetricId();
        Name = name;
        Description = description;
        MetricType = metricType;
        Value = value;
        Unit = unit;
        Source = source;
        Timestamp = DateTime.UtcNow;
        Labels = labels ?? new Dictionary<string, string>();
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void UpdateValue(decimal value)
    {
        Value = value;
        Timestamp = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GenerateMetricId() => $"met_{Guid.NewGuid():N}";
}

// ============================================================================
// CHECKOUT SESSION ENTITY
// ============================================================================

public class CheckoutSession : BaseEntity
{
    public string SessionId { get; private set; } = string.Empty;
    public string MerchantId { get; private set; } = string.Empty;
    public string? OrderId { get; private set; }
    public string Status { get; private set; } = string.Empty; // "pending", "completed", "expired", "cancelled"
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string? CustomerEmail { get; private set; }
    public string? CustomerName { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? PaymentIntentId { get; private set; }
    public string? SuccessUrl { get; private set; }
    public string? CancelUrl { get; private set; }
    public List<string> PaymentMethods { get; private set; } = new();
    public Dictionary<string, string> CustomerData { get; private set; } = new();
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private CheckoutSession() { } // For EF Core

    public CheckoutSession(
        string merchantId,
        decimal amount,
        string currency,
        string? customerEmail = null,
        string? customerName = null,
        string? orderId = null,
        DateTime? expiresAt = null,
        string? successUrl = null,
        string? cancelUrl = null,
        List<string>? paymentMethods = null,
        Dictionary<string, string>? customerData = null,
        Dictionary<string, string>? metadata = null)
    {
        SessionId = GenerateSessionId();
        MerchantId = merchantId;
        OrderId = orderId;
        Amount = amount;
        Currency = currency;
        CustomerEmail = customerEmail;
        CustomerName = customerName;
        Status = "pending";
        ExpiresAt = expiresAt ?? DateTime.UtcNow.AddMinutes(30); // Default 30 minutes
        SuccessUrl = successUrl;
        CancelUrl = cancelUrl;
        PaymentMethods = paymentMethods ?? new List<string>();
        CustomerData = customerData ?? new Dictionary<string, string>();
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void Complete(string paymentIntentId)
    {
        Status = "completed";
        PaymentIntentId = paymentIntentId;
        CompletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        Status = "cancelled";
        UpdatedAt = DateTime.UtcNow;
    }

    public void Expire()
    {
        Status = "expired";
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsExpired() => DateTime.UtcNow > ExpiresAt;

    private static string GenerateSessionId() => $"cs_{Guid.NewGuid():N}";
}
