using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Checkout;

// ============================================================================
// CHECKOUT COMMAND CONTRACTS
// ============================================================================

// Initialize Checkout Session Command
public record InitializeCheckoutSessionCommand(
    string MerchantId,
    string OrderId,
    CheckoutConfigDto Configuration,
    CheckoutCustomerDto Customer,
    List<CheckoutItemDto> Items,
    CheckoutAddressDto? ShippingAddress = null,
    CheckoutAddressDto? BillingAddress = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<InitializeCheckoutSessionResponse>;

public record InitializeCheckoutSessionResponse(
    string CheckoutSessionId,
    string PublicKey,
    string ClientSecret,
    List<AvailablePaymentMethodDto> AvailablePaymentMethods,
    CheckoutTotalsDto Totals,
    DateTime ExpiresAt,
    string CheckoutUrl,
    Dictionary<string, object> Configuration
);

// Update Checkout Session Command
public record UpdateCheckoutSessionCommand(
    string CheckoutSessionId,
    CheckoutCustomerDto? Customer = null,
    CheckoutAddressDto? ShippingAddress = null,
    CheckoutAddressDto? BillingAddress = null,
    List<CheckoutItemDto>? Items = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateCheckoutSessionResponse>;

public record UpdateCheckoutSessionResponse(
    string CheckoutSessionId,
    CheckoutTotalsDto UpdatedTotals,
    List<AvailablePaymentMethodDto> AvailablePaymentMethods,
    DateTime UpdatedAt,
    List<string> ChangedFields
);

// Apply Discount Code Command
public record ApplyDiscountCodeCommand(
    string CheckoutSessionId,
    string DiscountCode
) : ICommand<ApplyDiscountCodeResponse>;

public record ApplyDiscountCodeResponse(
    string CheckoutSessionId,
    DiscountDto AppliedDiscount,
    CheckoutTotalsDto UpdatedTotals,
    DateTime AppliedAt
);

// Remove Discount Command
public record RemoveDiscountCommand(
    string CheckoutSessionId,
    string? DiscountId = null
) : ICommand<RemoveDiscountResponse>;

public record RemoveDiscountResponse(
    string CheckoutSessionId,
    CheckoutTotalsDto UpdatedTotals,
    DateTime RemovedAt
);

// Calculate Shipping Command
public record CalculateShippingCommand(
    string CheckoutSessionId,
    CheckoutAddressDto ShippingAddress,
    string? ShippingMethod = null
) : ICommand<CalculateShippingResponse>;

public record CalculateShippingResponse(
    string CheckoutSessionId,
    List<ShippingOptionDto> AvailableOptions,
    ShippingOptionDto? SelectedOption,
    CheckoutTotalsDto UpdatedTotals
);

// Calculate Tax Command
public record CalculateTaxCommand(
    string CheckoutSessionId,
    CheckoutAddressDto BillingAddress,
    CheckoutAddressDto? ShippingAddress = null
) : ICommand<CalculateTaxResponse>;

public record CalculateTaxResponse(
    string CheckoutSessionId,
    List<TaxBreakdownDto> TaxBreakdown,
    decimal TotalTax,
    CheckoutTotalsDto UpdatedTotals
);

// Complete Checkout Command
public record CompleteCheckoutCommand(
    string CheckoutSessionId,
    PaymentMethodDto PaymentMethod,
    bool SavePaymentMethod = false,
    Dictionary<string, string> Metadata = null!
) : ICommand<CompleteCheckoutResponse>;

public record CompleteCheckoutResponse(
    string CheckoutSessionId,
    string PaymentId,
    string OrderId,
    string Status, // "completed", "requires_action", "failed"
    CheckoutTotalsDto FinalTotals,
    DateTime CompletedAt,
    PaymentActionDto? RequiredAction,
    string? ErrorMessage
);

// Cancel Checkout Session Command
public record CancelCheckoutSessionCommand(
    string CheckoutSessionId,
    string? Reason = null
) : ICommand<CancelCheckoutSessionResponse>;

public record CancelCheckoutSessionResponse(
    string CheckoutSessionId,
    string Status,
    DateTime CancelledAt,
    string? Reason
);

// ============================================================================
// CHECKOUT QUERY CONTRACTS
// ============================================================================

// Get Checkout Session Query
public record GetCheckoutSessionQuery(
    string CheckoutSessionId
) : IQuery<GetCheckoutSessionResponse>;

public record GetCheckoutSessionResponse(
    string CheckoutSessionId,
    string MerchantId,
    string OrderId,
    string Status,
    CheckoutConfigReadDto Configuration,
    CheckoutCustomerReadDto Customer,
    List<CheckoutItemReadDto> Items,
    CheckoutAddressReadDto? ShippingAddress,
    CheckoutAddressReadDto? BillingAddress,
    List<AvailablePaymentMethodDto> AvailablePaymentMethods,
    List<ShippingOptionDto> ShippingOptions,
    List<DiscountReadDto> AppliedDiscounts,
    CheckoutTotalsDto Totals,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime ExpiresAt,
    Dictionary<string, string> Metadata
);

// Get Available Payment Methods Query
public record GetAvailablePaymentMethodsQuery(
    string MerchantId,
    decimal Amount,
    string Currency,
    string? Country = null,
    string? CustomerId = null
) : IQuery<GetAvailablePaymentMethodsResponse>;

public record GetAvailablePaymentMethodsResponse(
    string MerchantId,
    List<AvailablePaymentMethodDto> PaymentMethods,
    Dictionary<string, object> Configuration
);

// Validate Discount Code Query
public record ValidateDiscountCodeQuery(
    string MerchantId,
    string DiscountCode,
    decimal OrderAmount,
    string Currency,
    string? CustomerId = null
) : IQuery<ValidateDiscountCodeResponse>;

public record ValidateDiscountCodeResponse(
    string DiscountCode,
    bool IsValid,
    DiscountDto? Discount,
    string? ErrorMessage,
    DateTime? ExpiresAt
);

// Get Shipping Options Query
public record GetShippingOptionsQuery(
    string MerchantId,
    CheckoutAddressDto OriginAddress,
    CheckoutAddressDto DestinationAddress,
    List<CheckoutItemDto> Items
) : IQuery<GetShippingOptionsResponse>;

public record GetShippingOptionsResponse(
    List<ShippingOptionDto> Options,
    ShippingOptionDto? RecommendedOption
);

// Calculate Checkout Totals Query
public record CalculateCheckoutTotalsQuery(
    string MerchantId,
    List<CheckoutItemDto> Items,
    List<DiscountDto>? Discounts = null,
    ShippingOptionDto? Shipping = null,
    List<TaxBreakdownDto>? Taxes = null,
    string Currency = "USD"
) : IQuery<CalculateCheckoutTotalsResponse>;

public record CalculateCheckoutTotalsResponse(
    CheckoutTotalsDto Totals,
    List<TotalsBreakdownDto> Breakdown
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record CheckoutConfigDto(
    List<string> EnabledPaymentMethods,
    string Currency,
    string ReturnUrl,
    string CancelUrl,
    string? WebhookUrl = null,
    bool RequireShipping = true,
    bool RequireBilling = true,
    bool AllowGuestCheckout = true,
    bool CollectPhoneNumber = false,
    Dictionary<string, object> CustomFields = null!,
    Dictionary<string, string> Metadata = null!
);

public record CheckoutConfigReadDto(
    List<string> EnabledPaymentMethods,
    string Currency,
    string ReturnUrl,
    string CancelUrl,
    string? WebhookUrl,
    bool RequireShipping,
    bool RequireBilling,
    bool AllowGuestCheckout,
    bool CollectPhoneNumber,
    Dictionary<string, object> CustomFields
);

public record CheckoutCustomerDto(
    string? CustomerId = null,
    string Email = "",
    string? Phone = null,
    string FirstName = "",
    string LastName = "",
    Dictionary<string, string> Metadata = null!
);

public record CheckoutCustomerReadDto(
    string? CustomerId,
    string Email,
    string? Phone,
    string FirstName,
    string LastName,
    bool IsGuest,
    Dictionary<string, string> Metadata
);

public record CheckoutItemDto(
    string ProductId,
    string Name,
    string Description,
    decimal UnitPrice,
    int Quantity,
    string Currency,
    string? Sku = null,
    string? Category = null,
    string? ImageUrl = null,
    bool IsDigital = false,
    Dictionary<string, string> Metadata = null!
);

public record CheckoutItemReadDto(
    string ProductId,
    string Name,
    string Description,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    string Currency,
    string? Sku,
    string? Category,
    string? ImageUrl,
    bool IsDigital,
    Dictionary<string, string> Metadata
);

public record CheckoutAddressDto(
    string Line1,
    string? Line2,
    string City,
    string State,
    string PostalCode,
    string Country,
    string? CompanyName = null
);

public record CheckoutAddressReadDto(
    string Line1,
    string? Line2,
    string City,
    string State,
    string PostalCode,
    string Country,
    string? CompanyName
);

public record DiscountDto(
    string DiscountId,
    string Code,
    string Type, // "percentage", "fixed_amount", "buy_x_get_y"
    decimal Value,
    string Currency,
    decimal? MinimumAmount = null,
    decimal? MaximumDiscount = null,
    List<string>? ApplicableProducts = null,
    DateTime? ExpiresAt = null,
    int? UsageLimit = null,
    int UsageCount = 0
);

public record DiscountReadDto(
    string DiscountId,
    string Code,
    string Type,
    decimal Value,
    decimal AppliedAmount,
    string Currency,
    DateTime AppliedAt
);

public record ShippingOptionDto(
    string OptionId,
    string Name,
    string Description,
    decimal Cost,
    string Currency,
    int EstimatedDays,
    DateTime? EstimatedDeliveryDate = null,
    string? TrackingRequired = null,
    Dictionary<string, object> Metadata = null!
);

public record TaxBreakdownDto(
    string TaxType, // "sales_tax", "vat", "gst"
    string Name,
    decimal Rate,
    decimal Amount,
    string Currency,
    string? Jurisdiction = null
);

public record CheckoutTotalsDto(
    decimal SubTotal,
    decimal TaxTotal,
    decimal ShippingTotal,
    decimal DiscountTotal,
    decimal Total,
    string Currency
);

public record TotalsBreakdownDto(
    string Type, // "item", "tax", "shipping", "discount"
    string Name,
    decimal Amount,
    string Currency,
    Dictionary<string, object> Details
);

public record PaymentActionDto(
    string Type, // "redirect", "authentication", "confirmation"
    string RedirectUrl,
    Dictionary<string, object> Parameters
);

// ============================================================================
// PAYMENT METHOD DTOS
// ============================================================================

public record AvailablePaymentMethodDto(
    string Type, // "card", "bank_transfer", "digital_wallet", etc.
    string Name,
    string DisplayName,
    bool IsEnabled,
    decimal MinAmount,
    decimal MaxAmount,
    List<string> SupportedCurrencies,
    PaymentMethodCapabilitiesDto Capabilities,
    Dictionary<string, object> Configuration = null!
);

public record PaymentMethodDto(
    string Type,
    string Name,
    string DisplayName,
    string? Description = null,
    bool IsEnabled = true,
    decimal MinAmount = 0,
    decimal MaxAmount = decimal.MaxValue,
    List<string> SupportedCurrencies = null!,
    Dictionary<string, object> Configuration = null!,
    Dictionary<string, object> Metadata = null!
);

public record PaymentMethodCapabilitiesDto(
    bool SupportsAuthorization,
    bool SupportsCapture,
    bool SupportsRefunds,
    bool SupportsPartialRefunds,
    bool SupportsVoids,
    bool RequiresAuthentication,
    bool SupportsRecurring,
    bool SupportsInstallments,
    List<string> SupportedCountries = null!
);

public record CardPaymentMethodDto(
    string Brand, // "visa", "mastercard", "amex"
    string Last4,
    int ExpiryMonth,
    int ExpiryYear,
    string? Fingerprint = null,
    string? Country = null,
    bool? IsDebit = null
) : PaymentMethodDto("card", "Card", "Credit/Debit Card");

public record BankTransferMethodDto(
    string AccountType,
    string Last4,
    string? BankName = null,
    string? Country = null
) : PaymentMethodDto("bank_transfer", "Bank Transfer", "Bank Transfer");

public record DigitalWalletMethodDto(
    string WalletType, // "paypal", "apple_pay", "google_pay"
    string? Email = null,
    string? Phone = null
) : PaymentMethodDto("digital_wallet", "Digital Wallet", "Digital Wallet");
