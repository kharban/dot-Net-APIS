namespace Aleefi.Api.Domain;

/// <summary>Lifecycle states of a booking, from initial request through completion.</summary>
public enum BookingStatus
{
    Requested = 0,
    Accepted = 1,
    Declined = 2,
    Confirmed = 3,
    InProgress = 4,
    Completed = 5,
    Cancelled = 6
}

/// <summary>The kind of pet-sitting service being offered/booked.</summary>
public enum ServiceType
{
    Boarding = 0,       // overnight at sitter's home
    HouseSitting = 1,   // sitter stays at owner's home
    DropInVisit = 2,
    DogWalking = 3,
    DoggyDayCare = 4,
    BehaviouristConsultation = 5,
    Grooming = 6,
    Training = 7
}

/// <summary>Sitter cancellation policy tiers, mirroring Rover/Petsy conventions.</summary>
public enum CancellationPolicy
{
    Flexible = 0,
    Moderate = 1,
    Strict = 2
}

/// <summary>KYC / ID verification state for a Provider (pet sitter).</summary>
public enum VerificationStatus
{
    NotSubmitted = 0,
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum PetSpecies
{
    Dog = 0,
    Cat = 1,
    Bird = 2,
    Rabbit = 3,
    Other = 4
}

public enum PetSize
{
    Small = 0,
    Medium = 1,
    Large = 2,
    ExtraLarge = 3
}

public enum PetSex
{
    Male = 0,
    Female = 1
}

public enum PaymentStatus
{
    Pending = 0,
    Authorized = 1,
    Captured = 2,
    Failed = 3,
    Refunded = 4
}

public enum PayoutStatus
{
    Pending = 0,
    Processing = 1,
    Paid = 2,
    Failed = 3
}

/// <summary>Which bilingual CMS page a <see cref="CmsContent"/> row represents.</summary>
public enum CmsPageType
{
    AboutCustomer = 0,
    AboutSitter = 1,
    PrivacyCustomer = 2,
    PrivacySitter = 3,
    TermsCustomer = 4,
    TermsSitter = 5
}

public enum NotificationType
{
    BookingRequested = 0,
    BookingAccepted = 1,
    BookingDeclined = 2,
    BookingConfirmed = 3,
    ReportCardPosted = 4,
    CheckIn = 5,
    CheckOut = 6,
    BookingCompleted = 7,
    BookingCancelled = 8,
    PaymentCaptured = 9,
    PayoutSent = 10,
    NewMessage = 11,
    NewReview = 12,
    KycApproved = 13,
    KycRejected = 14,
    General = 15
}

/// <summary>Role assigned at account creation; also mirrored into JWT role claims.</summary>
public enum UserRole
{
    Customer = 0,
    Provider = 1,
    Admin = 2
}
