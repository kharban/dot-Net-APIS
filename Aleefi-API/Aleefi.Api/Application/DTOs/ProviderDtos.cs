using Aleefi.Api.Domain;

namespace Aleefi.Api.Application.DTOs;

public record ProviderProfileDto(
    int Id, string FullName, string? ProfilePhotoUrl, string? BioEn, string? BioAr, string? City,
    string? ServiceArea, double ServiceRadiusKm, VerificationStatus VerificationStatus, bool IsApproved,
    bool IsOnline, CancellationPolicy CancellationPolicy, string? PayoutIban, string? PayoutBankName,
    double AverageRating, int ReviewCount, int CompletedBookingsCount, List<string> HomePhotoUrls,
    List<SitterServiceDto> Services);

public record UpdateProviderProfileRequest(
    string FullName, string? ProfilePhotoUrl, string? BioEn, string? BioAr, string? City,
    string? ServiceArea, double? Latitude, double? Longitude, double? ServiceRadiusKm,
    CancellationPolicy? CancellationPolicy, string? PayoutIban, string? PayoutBankName);

public record SubmitKycRequest(string NationalIdOrIqama, string IdDocumentUrl, DateOnly DateOfBirth);

public record SitterServiceDto(int ServiceCategoryId, string NameEn, string NameAr, decimal Rate, decimal ExtraPetFee, bool IsActive);
public record UpsertSitterServiceRequest(int ServiceCategoryId, decimal Rate, decimal ExtraPetFee, bool IsActive);

public record AddHomePhotoRequest(string PhotoUrl, int SortOrder);

public record SetAvailabilityRequest(DateOnly Date, bool IsAvailable, string? Note);
public record AvailabilitySlotDto(DateOnly Date, bool IsAvailable, string? Note);
