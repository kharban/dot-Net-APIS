using Aleefi.Api.Domain;

namespace Aleefi.Api.Application.DTOs;

public record CreateBookingRequest(
    int ProviderId,
    int ServiceCategoryId,
    List<int> PetIds,
    DateOnly StartDate,
    DateOnly EndDate,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? OwnerNotes);

public record DeclineBookingRequest(string Reason);
public record CancelBookingRequest(string Reason);

public record ReportCardRequest(string? PhotoUrl, string? Notes, double? Latitude, double? Longitude);
public record CheckEventRequest(bool IsCheckOut, string? PhotoUrl, string? Notes, double Latitude, double Longitude);

public record PriceBreakdownDto(
    decimal BaseRate,
    decimal ExtraPetFeeTotal,
    decimal SubTotal,
    decimal PlatformCommissionAmount,
    decimal VatRate,
    decimal VatAmount,
    decimal TotalAmount,
    decimal SitterPayoutAmount);

public record BookingDto(
    int Id,
    int CustomerId,
    string CustomerName,
    int ProviderId,
    string ProviderName,
    int ServiceCategoryId,
    string ServiceNameEn,
    string ServiceNameAr,
    BookingStatus Status,
    DateOnly StartDate,
    DateOnly EndDate,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    int DurationUnits,
    List<string> PetNames,
    string? OwnerNotes,
    string? DeclineReason,
    string? CancellationReason,
    PriceBreakdownDto Price,
    DateTime RequestedAtUtc,
    DateTime? RespondedAtUtc,
    DateTime? ConfirmedAtUtc,
    DateTime? CompletedAtUtc,
    DateTime? CancelledAtUtc);

public record ReportCardDto(int Id, bool IsCheckEvent, bool? IsCheckOut, string? PhotoUrl, string? Notes, double? Latitude, double? Longitude, DateTime CreatedAtUtc);

public record SitterSearchResultDto(
    int ProviderId,
    string FullName,
    string? ProfilePhotoUrl,
    string? City,
    double AverageRating,
    int ReviewCount,
    int CompletedBookingsCount,
    decimal Rate,
    decimal ExtraPetFee,
    CancellationPolicy CancellationPolicy,
    bool IsOnline);
