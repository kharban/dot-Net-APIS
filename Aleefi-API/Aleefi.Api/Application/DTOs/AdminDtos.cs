using Aleefi.Api.Domain;

namespace Aleefi.Api.Application.DTOs;

public record AdminCustomerListItemDto(int Id, string FullName, string PhoneNumber, string? City, bool IsBlocked, int PetCount, int BookingCount, DateTime CreatedAtUtc);
public record AdminProviderListItemDto(int Id, string FullName, string PhoneNumber, string? City, VerificationStatus VerificationStatus, bool IsApproved, bool IsBlocked, double AverageRating, DateTime CreatedAtUtc);

public record KycReviewRequest(bool Approve, string? RejectionReason);
public record BlockUserRequest(bool Block, string? Reason);

public record AdminBookingListItemDto(int Id, string CustomerName, string ProviderName, string ServiceNameEn, BookingStatus Status, DateOnly StartDate, DateOnly EndDate, decimal TotalAmount, DateTime RequestedAtUtc);

public record DashboardKpiDto(
    int TotalCustomers, int TotalProviders, int PendingKyc, int TotalBookings,
    int ActiveBookings, int CompletedBookings, decimal GrossRevenueSar, decimal PlatformCommissionSar, decimal PendingPayoutsSar);

public record BookingsByStatusPointDto(string Status, int Count);
public record RevenueByMonthPointDto(string Month, decimal RevenueSar);

public record DashboardChartsDto(List<BookingsByStatusPointDto> BookingsByStatus, List<RevenueByMonthPointDto> RevenueByMonth);
