using Aleefi.Api.Domain;

namespace Aleefi.Api.Application.DTOs;

public record CategoryDto(int Id, ServiceType Type, string NameEn, string NameAr, string? DescriptionEn, string? DescriptionAr, string? IconUrl, bool IsOvernight, bool IsAddOn, int SortOrder);
public record UpsertCategoryRequest(ServiceType Type, string NameEn, string NameAr, string? DescriptionEn, string? DescriptionAr, string? IconUrl, bool IsOvernight, bool IsAddOn, bool IsActive, int SortOrder);

public record ReviewDto(int Id, int BookingId, int ProviderId, string CustomerName, int Rating, string? Comment, string? ProviderReply, DateTime CreatedAtUtc);
public record CreateReviewRequest(int BookingId, int Rating, string? Comment);
public record ReplyReviewRequest(string Reply);

public record ChatMessageDto(int Id, int BookingId, UserRole SenderRole, string? Text, string? AttachmentUrl, bool IsRead, DateTime SentAtUtc);
public record SendChatMessageRequest(string? Text, string? AttachmentUrl);

public record NotificationDto(int Id, NotificationType Type, string TitleEn, string TitleAr, string? BodyEn, string? BodyAr, int? RelatedBookingId, bool IsRead, DateTime CreatedAtUtc);
public record BroadcastNotificationRequest(UserRole? TargetRole, string TitleEn, string TitleAr, string? BodyEn, string? BodyAr);

public record CmsContentDto(CmsPageType PageType, string TitleEn, string TitleAr, string BodyEn, string BodyAr, DateTime UpdatedAtUtc);
public record UpsertCmsContentRequest(string TitleEn, string TitleAr, string BodyEn, string BodyAr);

public record FaqDto(int Id, string QuestionEn, string QuestionAr, string AnswerEn, string AnswerAr, UserRole? Audience, int SortOrder);
public record UpsertFaqRequest(string QuestionEn, string QuestionAr, string AnswerEn, string AnswerAr, UserRole? Audience, int SortOrder, bool IsActive);

public record PublicSettingDto(string Key, string Value, string? Description);
public record UpsertSettingRequest(string Key, string Value, string? Description, bool IsPublic);

public record CaptureMockPaymentRequest(string PaymentMethodToken);
public record PaymentDto(int Id, int BookingId, decimal Amount, string Currency, PaymentStatus Status, string? PaymentMethodToken, string? GatewayTransactionId, DateTime? CapturedAtUtc);
public record SettlePayoutRequest(string Reference, string? AdminNotes);
public record PayoutDto(int Id, int ProviderId, string ProviderName, int BookingId, decimal Amount, PayoutStatus Status, string? DestinationIban, string? Reference, DateTime CreatedAtUtc, DateTime? SettledAtUtc);
