using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Notifications;

// ============================================================================
// NOTIFICATION COMMAND CONTRACTS
// ============================================================================

// Send Notification Command
public record SendNotificationCommand(
    string NotificationId,
    string RecipientId,
    string RecipientType, // "merchant", "customer", "admin"
    string NotificationType, // "email", "sms", "push", "webhook", "in_app"
    string Template,
    Dictionary<string, object> TemplateData,
    NotificationPriorityLevel Priority = NotificationPriorityLevel.Normal,
    DateTime? ScheduledAt = null,
    NotificationChannelDto Channel = null!,
    Dictionary<string, string> Metadata = null!
) : ICommand<SendNotificationResponse>;

public record SendNotificationResponse(
    string NotificationId,
    string DeliveryId,
    string Status,
    DateTime ScheduledAt,
    DateTime? EstimatedDelivery,
    string Channel
);

// Send Bulk Notifications Command
public record SendBulkNotificationsCommand(
    string CampaignId,
    string Template,
    List<BulkNotificationRecipientDto> Recipients,
    Dictionary<string, object> CommonTemplateData,
    NotificationPriorityLevel Priority = NotificationPriorityLevel.Normal,
    DateTime? ScheduledAt = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<SendBulkNotificationsResponse>;

public record SendBulkNotificationsResponse(
    string CampaignId,
    int TotalRecipients,
    int SuccessfulScheduled,
    int Failed,
    List<string> DeliveryIds,
    DateTime ScheduledAt
);

// Create Notification Template Command
public record CreateNotificationTemplateCommand(
    string TemplateId,
    string Name,
    string Description,
    string NotificationType,
    string Subject,
    string Body,
    Dictionary<string, string> Variables,
    bool IsActive = true,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateNotificationTemplateResponse>;

public record CreateNotificationTemplateResponse(
    string TemplateId,
    string Name,
    string NotificationType,
    bool IsActive,
    DateTime CreatedAt
);

// Update Notification Template Command
public record UpdateNotificationTemplateCommand(
    string TemplateId,
    string? Name = null,
    string? Description = null,
    string? Subject = null,
    string? Body = null,
    Dictionary<string, string>? Variables = null,
    bool? IsActive = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateNotificationTemplateResponse>;

public record UpdateNotificationTemplateResponse(
    string TemplateId,
    string Name,
    bool IsActive,
    DateTime UpdatedAt
);

// Create Notification Preference Command
public record CreateNotificationPreferenceCommand(
    string UserId,
    string UserType, // "merchant", "customer"
    Dictionary<string, NotificationChannelPreferenceDto> ChannelPreferences,
    Dictionary<string, bool> EventPreferences,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateNotificationPreferenceResponse>;

public record CreateNotificationPreferenceResponse(
    string PreferenceId,
    string UserId,
    string UserType,
    DateTime CreatedAt
);

// Update Notification Preference Command
public record UpdateNotificationPreferenceCommand(
    string PreferenceId,
    Dictionary<string, NotificationChannelPreferenceDto>? ChannelPreferences = null,
    Dictionary<string, bool>? EventPreferences = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateNotificationPreferenceResponse>;

public record UpdateNotificationPreferenceResponse(
    string PreferenceId,
    string UserId,
    DateTime UpdatedAt
);

// Cancel Scheduled Notification Command
public record CancelScheduledNotificationCommand(
    string NotificationId,
    string CancellationReason,
    Dictionary<string, string> Metadata = null!
) : ICommand<CancelScheduledNotificationResponse>;

public record CancelScheduledNotificationResponse(
    string NotificationId,
    string Status,
    DateTime CancelledAt,
    string CancellationReason
);

// Retry Failed Notification Command
public record RetryFailedNotificationCommand(
    string NotificationId,
    NotificationChannelDto? AlternativeChannel = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<RetryFailedNotificationResponse>;

public record RetryFailedNotificationResponse(
    string NotificationId,
    string NewDeliveryId,
    string Status,
    DateTime RetryScheduledAt
);

// Update Delivery Status Command
public record UpdateDeliveryStatusCommand(
    string DeliveryId,
    string Status,
    string? FailureReason = null,
    DateTime? DeliveredAt = null,
    Dictionary<string, object> DeliveryMetadata = null!
) : ICommand<UpdateDeliveryStatusResponse>;

public record UpdateDeliveryStatusResponse(
    string DeliveryId,
    string Status,
    DateTime UpdatedAt
);

// ============================================================================
// NOTIFICATION QUERY CONTRACTS
// ============================================================================

// Get Notification Details Query
public record GetNotificationDetailsQuery(
    string NotificationId
) : IQuery<GetNotificationDetailsResponse>;

public record GetNotificationDetailsResponse(
    string NotificationId,
    string RecipientId,
    string RecipientType,
    string NotificationType,
    string Template,
    string Subject,
    string Body,
    string Status,
    NotificationChannelReadDto Channel,
    List<NotificationDeliveryDto> Deliveries,
    DateTime CreatedAt,
    DateTime? ScheduledAt,
    DateTime? DeliveredAt,
    Dictionary<string, object> TemplateData,
    Dictionary<string, string> Metadata
);

// Search Notifications Query
public record SearchNotificationsQuery(
    string? RecipientId = null,
    string? RecipientType = null,
    string? NotificationType = null,
    string? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<SearchNotificationsResponse>;

public record SearchNotificationsResponse(
    List<NotificationSummaryDto> Notifications,
    int TotalCount,
    int PageNumber,
    int PageSize,
    NotificationSearchMetrics Metrics
);

public record NotificationSummaryDto(
    string NotificationId,
    string RecipientId,
    string RecipientType,
    string NotificationType,
    string Subject,
    string Status,
    DateTime CreatedAt,
    DateTime? ScheduledAt,
    DateTime? DeliveredAt
);

public record NotificationSearchMetrics(
    int TotalNotifications,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, int> TypeBreakdown,
    decimal DeliveryRate,
    decimal FailureRate
);

// Get Notification Template Query
public record GetNotificationTemplateQuery(
    string TemplateId
) : IQuery<GetNotificationTemplateResponse>;

public record GetNotificationTemplateResponse(
    string TemplateId,
    string Name,
    string Description,
    string NotificationType,
    string Subject,
    string Body,
    Dictionary<string, string> Variables,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    Dictionary<string, string> Metadata
);

// Search Notification Templates Query
public record SearchNotificationTemplatesQuery(
    string? NotificationType = null,
    bool? IsActive = null,
    string? SearchTerm = null
) : IQuery<SearchNotificationTemplatesResponse>;

public record SearchNotificationTemplatesResponse(
    List<NotificationTemplateSummaryDto> Templates,
    int TotalCount
);

public record NotificationTemplateSummaryDto(
    string TemplateId,
    string Name,
    string Description,
    string NotificationType,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastUsed
);

// Get User Notification Preferences Query
public record GetUserNotificationPreferencesQuery(
    string UserId,
    string UserType
) : IQuery<GetUserNotificationPreferencesResponse>;

public record GetUserNotificationPreferencesResponse(
    string PreferenceId,
    string UserId,
    string UserType,
    Dictionary<string, NotificationChannelPreferenceReadDto> ChannelPreferences,
    Dictionary<string, bool> EventPreferences,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    Dictionary<string, string> Metadata
);

// Get Notification Analytics Query
public record GetNotificationAnalyticsQuery(
    string? RecipientType = null,
    string? NotificationType = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string GroupBy = "Day"
) : IQuery<GetNotificationAnalyticsResponse>;

public record GetNotificationAnalyticsResponse(
    List<NotificationAnalyticsDataPoint> DataPoints,
    NotificationAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record NotificationAnalyticsDataPoint(
    DateTime Date,
    int TotalSent,
    int TotalDelivered,
    int TotalFailed,
    decimal DeliveryRate,
    decimal FailureRate,
    Dictionary<string, int> TypeBreakdown,
    Dictionary<string, int> ChannelBreakdown
);

public record NotificationAnalyticsSummary(
    int TotalNotifications,
    int TotalDelivered,
    int TotalFailed,
    decimal OverallDeliveryRate,
    decimal OverallFailureRate,
    Dictionary<string, decimal> DeliveryRateByChannel,
    Dictionary<string, decimal> DeliveryRateByType,
    List<string> TopFailureReasons
);

// Get Delivery Report Query
public record GetDeliveryReportQuery(
    string? CampaignId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? NotificationType = null
) : IQuery<GetDeliveryReportResponse>;

public record GetDeliveryReportResponse(
    List<DeliveryReportItemDto> DeliveryItems,
    DeliveryReportSummary Summary,
    DateTime GeneratedAt
);

public record DeliveryReportItemDto(
    string NotificationId,
    string RecipientId,
    string NotificationType,
    string Channel,
    string Status,
    DateTime CreatedAt,
    DateTime? DeliveredAt,
    string? FailureReason,
    int RetryCount
);

public record DeliveryReportSummary(
    int TotalNotifications,
    int Delivered,
    int Failed,
    int Pending,
    decimal DeliveryRate,
    decimal FailureRate,
    Dictionary<string, int> ChannelPerformance,
    List<string> CommonFailureReasons
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record NotificationChannelDto(
    string Type, // "email", "sms", "push", "webhook", "in_app"
    EmailChannelDto? Email = null,
    SmsChannelDto? Sms = null,
    PushChannelDto? Push = null,
    WebhookChannelDto? Webhook = null,
    InAppChannelDto? InApp = null
);

public record NotificationChannelReadDto(
    string Type,
    EmailChannelDto? Email,
    SmsChannelDto? Sms,
    PushChannelDto? Push,
    WebhookChannelDto? Webhook,
    InAppChannelDto? InApp
);

public record EmailChannelDto(
    string ToAddress,
    string? FromAddress = null,
    string? FromName = null,
    List<string>? CcAddresses = null,
    List<string>? BccAddresses = null,
    List<AttachmentDto>? Attachments = null
);

public record SmsChannelDto(
    string PhoneNumber,
    string? FromNumber = null
);

public record PushChannelDto(
    string DeviceToken,
    string Platform, // "ios", "android", "web"
    string? Sound = null,
    string? Icon = null,
    Dictionary<string, object>? CustomData = null
);

public record WebhookChannelDto(
    string Url,
    string Method = "POST",
    Dictionary<string, string>? Headers = null,
    string? Secret = null,
    int? TimeoutSeconds = null,
    int? MaxRetries = null
);

public record InAppChannelDto(
    string UserId,
    string? Category = null,
    bool? RequiresAction = null
);

public record AttachmentDto(
    string FileName,
    string ContentType,
    byte[] Content
);

public record BulkNotificationRecipientDto(
    string RecipientId,
    string RecipientType,
    NotificationChannelDto Channel,
    Dictionary<string, object>? PersonalTemplateData = null
);

public record NotificationChannelPreferenceDto(
    bool Enabled,
    string? PreferredTime = null, // HH:mm format
    List<string>? AllowedDays = null, // Monday, Tuesday, etc.
    bool? QuietHours = null
);

public record NotificationChannelPreferenceReadDto(
    bool Enabled,
    string? PreferredTime,
    List<string>? AllowedDays,
    bool? QuietHours
);

public record NotificationDeliveryDto(
    string DeliveryId,
    string Channel,
    string Status, // "pending", "sent", "delivered", "failed", "cancelled"
    DateTime CreatedAt,
    DateTime? SentAt,
    DateTime? DeliveredAt,
    string? FailureReason,
    int RetryCount,
    Dictionary<string, object> DeliveryMetadata
);

public enum NotificationPriorityLevel
{
    Low = 1,
    Normal = 2,
    High = 3,
    Critical = 4
}

public enum NotificationStatus
{
    Draft,
    Scheduled,
    Sent,
    Delivered,
    Failed,
    Cancelled,
    Expired
}

public enum DeliveryStatus
{
    Pending,
    Sent,
    Delivered,
    Failed,
    Bounced,
    Cancelled
}
