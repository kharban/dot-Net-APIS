using Aleefi.Api.Application.Services;
using Aleefi.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Infrastructure.Data;

/// <summary>Seeds bilingual categories, settings, CMS/FAQ content, and demo accounts so the API is immediately demoable.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AleefiDbContext db)
    {
        await SeedSettingsAsync(db);
        await SeedCategoriesAsync(db);
        await SeedContentAsync(db);
        await SeedFaqsAsync(db);
        await SeedAdminAsync(db);
        await SeedDemoDataAsync(db);
    }

    private static async Task SeedSettingsAsync(AleefiDbContext db)
    {
        if (await db.Settings.AnyAsync()) return;

        db.Settings.AddRange(
            new Setting { Key = Setting.PlatformCommissionPercent, Value = "15", Description = "Platform commission taken from the sitter's payout (%).", IsPublic = true },
            new Setting { Key = Setting.VatPercent, Value = "15", Description = "Saudi VAT applied to every invoice line (%).", IsPublic = true });

        await db.SaveChangesAsync();
    }

    private static async Task SeedCategoriesAsync(AleefiDbContext db)
    {
        if (await db.ServiceCategories.AnyAsync()) return;

        db.ServiceCategories.AddRange(
            new ServiceCategory { Type = ServiceType.Boarding, NameEn = "Boarding", NameAr = "الإقامة الكاملة", DescriptionEn = "Overnight care at the sitter's home.", DescriptionAr = "رعاية ليلية في منزل مقدم الرعاية.", IsOvernight = true, SortOrder = 1 },
            new ServiceCategory { Type = ServiceType.HouseSitting, NameEn = "House Sitting", NameAr = "الإقامة في المنزل", DescriptionEn = "Sitter stays overnight at your home.", DescriptionAr = "يقيم مقدم الرعاية في منزلك ليلاً.", IsOvernight = true, SortOrder = 2 },
            new ServiceCategory { Type = ServiceType.DropInVisit, NameEn = "Drop-In Visit", NameAr = "زيارة منزلية", DescriptionEn = "A short visit to feed and check on your pet.", DescriptionAr = "زيارة قصيرة لإطعام حيوانك الأليف والاطمئنان عليه.", IsOvernight = false, SortOrder = 3 },
            new ServiceCategory { Type = ServiceType.DogWalking, NameEn = "Dog Walking", NameAr = "المشي مع الكلاب", DescriptionEn = "A walk around the neighborhood.", DescriptionAr = "نزهة في الحي.", IsOvernight = false, SortOrder = 4 },
            new ServiceCategory { Type = ServiceType.DoggyDayCare, NameEn = "Doggy Day Care", NameAr = "الرعاية النهارية", DescriptionEn = "Daytime care at the sitter's home.", DescriptionAr = "رعاية نهارية في منزل مقدم الرعاية.", IsOvernight = false, SortOrder = 5 },
            new ServiceCategory { Type = ServiceType.BehaviouristConsultation, NameEn = "Behaviourist Consultation", NameAr = "استشارة سلوكية", DescriptionEn = "Professional advice for behavioral issues.", DescriptionAr = "استشارة احترافية للمشاكل السلوكية.", IsAddOn = true, SortOrder = 6 },
            new ServiceCategory { Type = ServiceType.Grooming, NameEn = "Grooming", NameAr = "العناية والتجميل", DescriptionEn = "Bathing, brushing, and trimming.", DescriptionAr = "استحمام وتنظيف وتشذيب.", IsAddOn = true, SortOrder = 7 },
            new ServiceCategory { Type = ServiceType.Training, NameEn = "Training", NameAr = "التدريب", DescriptionEn = "Obedience and behavior training sessions.", DescriptionAr = "جلسات تدريب على الطاعة والسلوك.", IsAddOn = true, SortOrder = 8 });

        await db.SaveChangesAsync();
    }

    private static async Task SeedContentAsync(AleefiDbContext db)
    {
        if (await db.CmsContents.AnyAsync()) return;

        db.CmsContents.AddRange(
            new CmsContent { PageType = CmsPageType.AboutCustomer, TitleEn = "About Aleefi", TitleAr = "عن اليفي", BodyEn = "Aleefi connects pet owners across Saudi Arabia with trusted, verified pet sitters for boarding, walking, and more.", BodyAr = "يربط تطبيق اليفي أصحاب الحيوانات الأليفة في المملكة العربية السعودية بمقدمي رعاية موثوقين لخدمات الإقامة والمشي وغيرها." },
            new CmsContent { PageType = CmsPageType.AboutSitter, TitleEn = "Become a Sitter", TitleAr = "كن مقدم رعاية", BodyEn = "Earn money doing what you love — caring for pets. Set your own rates and schedule.", BodyAr = "اكسب المال من خلال ما تحب القيام به - رعاية الحيوانات الأليفة. حدد أسعارك وجدولك الخاص." },
            new CmsContent { PageType = CmsPageType.PrivacyCustomer, TitleEn = "Privacy Policy", TitleAr = "سياسة الخصوصية", BodyEn = "Aleefi respects your privacy and protects your personal data in accordance with Saudi regulations.", BodyAr = "يحترم اليفي خصوصيتك ويحمي بياناتك الشخصية وفقاً للأنظمة السعودية." },
            new CmsContent { PageType = CmsPageType.PrivacySitter, TitleEn = "Sitter Privacy Policy", TitleAr = "سياسة خصوصية مقدم الرعاية", BodyEn = "Your KYC documents are stored securely and used only for verification purposes.", BodyAr = "يتم تخزين مستندات التحقق الخاصة بك بشكل آمن وتستخدم لأغراض التحقق فقط." },
            new CmsContent { PageType = CmsPageType.TermsCustomer, TitleEn = "Terms of Service", TitleAr = "شروط الخدمة", BodyEn = "By using Aleefi you agree to our booking, cancellation, and payment terms.", BodyAr = "باستخدامك اليفي فإنك توافق على شروط الحجز والإلغاء والدفع الخاصة بنا." },
            new CmsContent { PageType = CmsPageType.TermsSitter, TitleEn = "Sitter Agreement", TitleAr = "اتفاقية مقدم الرعاية", BodyEn = "Sitters must maintain valid ID verification and comply with Aleefi's service standards.", BodyAr = "يجب على مقدمي الرعاية الحفاظ على تحقق هوية صالح والالتزام بمعايير خدمة اليفي." });

        await db.SaveChangesAsync();
    }

    private static async Task SeedFaqsAsync(AleefiDbContext db)
    {
        if (await db.Faqs.AnyAsync()) return;

        db.Faqs.AddRange(
            new Faq { QuestionEn = "How is pricing calculated?", QuestionAr = "كيف يتم حساب السعر؟", AnswerEn = "Sitter rate x duration + extra pet fee, plus platform commission and 15% VAT.", AnswerAr = "سعر مقدم الرعاية × المدة + رسوم الحيوان الإضافي، بالإضافة إلى عمولة المنصة وضريبة القيمة المضافة 15%.", SortOrder = 1 },
            new Faq { QuestionEn = "How do I verify my identity as a sitter?", QuestionAr = "كيف أتحقق من هويتي كمقدم رعاية؟", AnswerEn = "Submit your National ID or Iqama number and a document photo; our team reviews it within 24-48 hours.", AnswerAr = "أرسل رقم الهوية الوطنية أو الإقامة وصورة المستند؛ يراجعها فريقنا خلال 24-48 ساعة.", Audience = UserRole.Provider, SortOrder = 2 },
            new Faq { QuestionEn = "What cancellation policies are available?", QuestionAr = "ما هي سياسات الإلغاء المتاحة؟", AnswerEn = "Sitters choose Flexible, Moderate, or Strict when setting up their profile.", AnswerAr = "يختار مقدمو الرعاية بين مرنة أو متوسطة أو صارمة عند إعداد ملفهم الشخصي.", SortOrder = 3 });

        await db.SaveChangesAsync();
    }

    private static async Task SeedAdminAsync(AleefiDbContext db)
    {
        if (await db.AdminUsers.AnyAsync()) return;

        db.AdminUsers.Add(new AdminUser
        {
            Email = "admin@aleefi.sa",
            FullName = "Aleefi Admin",
            PasswordHash = PasswordHasher.Hash("Admin@12345")
        });

        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoDataAsync(AleefiDbContext db)
    {
        if (await db.Customers.AnyAsync()) return;

        var boarding = await db.ServiceCategories.FirstAsync(c => c.Type == ServiceType.Boarding);
        var walking = await db.ServiceCategories.FirstAsync(c => c.Type == ServiceType.DogWalking);
        var dayCare = await db.ServiceCategories.FirstAsync(c => c.Type == ServiceType.DoggyDayCare);
        var dropIn = await db.ServiceCategories.FirstAsync(c => c.Type == ServiceType.DropInVisit);

        // --- Customers ---
        var customer1User = new AppUser { PhoneNumber = "+966501234567", PhoneVerified = true, Role = UserRole.Customer, DateOfBirth = new DateOnly(1992, 3, 14) };
        var customer2User = new AppUser { PhoneNumber = "+966502345678", PhoneVerified = true, Role = UserRole.Customer, DateOfBirth = new DateOnly(1988, 7, 2) };
        db.AppUsers.AddRange(customer1User, customer2User);
        await db.SaveChangesAsync();

        var customer1 = new Customer { AppUserId = customer1User.Id, FullName = "Sara Al-Otaibi", City = "Riyadh", AddressLine = "Al Olaya District", Latitude = 24.7136, Longitude = 46.6753 };
        var customer2 = new Customer { AppUserId = customer2User.Id, FullName = "Faisal Al-Ghamdi", City = "Jeddah", AddressLine = "Al Rawdah District", Latitude = 21.5433, Longitude = 39.1728 };
        db.Customers.AddRange(customer1, customer2);
        await db.SaveChangesAsync();

        var petLuna = new Pet { CustomerId = customer1.Id, Name = "Luna", Species = PetSpecies.Dog, Breed = "Golden Retriever", AgeYears = 3, Size = PetSize.Large, Sex = PetSex.Female, IsSpayedOrNeutered = true, Temperament = "Friendly, energetic", MedicalNotes = "None" };
        var petMishmish = new Pet { CustomerId = customer2.Id, Name = "Mishmish", Species = PetSpecies.Cat, Breed = "Persian", AgeYears = 2, Size = PetSize.Small, Sex = PetSex.Male, IsSpayedOrNeutered = false, Temperament = "Shy around strangers" };
        db.Pets.AddRange(petLuna, petMishmish);
        await db.SaveChangesAsync();

        // --- Providers ---
        var provider1User = new AppUser { PhoneNumber = "+966551112233", PhoneVerified = true, Role = UserRole.Provider, DateOfBirth = new DateOnly(1995, 5, 20) };
        var provider2User = new AppUser { PhoneNumber = "+966552223344", PhoneVerified = true, Role = UserRole.Provider, DateOfBirth = new DateOnly(1990, 11, 9) };
        db.AppUsers.AddRange(provider1User, provider2User);
        await db.SaveChangesAsync();

        var provider1 = new Provider
        {
            AppUserId = provider1User.Id, FullName = "Nora Al-Harbi", City = "Riyadh",
            BioEn = "Certified pet lover with a spacious garden, perfect for boarding.",
            BioAr = "محبة معتمدة للحيوانات الأليفة مع حديقة واسعة، مثالية للإقامة الكاملة.",
            ServiceArea = "Northern Riyadh", Latitude = 24.7743, Longitude = 46.7386, ServiceRadiusKm = 15,
            NationalIdOrIqama = "1029384756", IdDocumentUrl = "https://example.com/kyc/nora-id.jpg",
            VerificationStatus = VerificationStatus.Approved, VerificationReviewedAtUtc = DateTime.UtcNow.AddDays(-30),
            IsApproved = true, IsOnline = true, CancellationPolicy = CancellationPolicy.Moderate,
            PayoutIban = "SA0380000000608010167519", PayoutBankName = "Al Rajhi Bank",
            AverageRating = 4.8, ReviewCount = 12, CompletedBookingsCount = 20
        };

        var provider2 = new Provider
        {
            AppUserId = provider2User.Id, FullName = "Khalid Al-Zahrani", City = "Dammam",
            BioEn = "Daily dog walker and day care provider, five years of experience.",
            BioAr = "مقدم خدمة المشي اليومي مع الكلاب والرعاية النهارية، خبرة خمس سنوات.",
            ServiceArea = "Central Dammam", Latitude = 26.4207, Longitude = 50.0888, ServiceRadiusKm = 10,
            NationalIdOrIqama = "2039485761", IdDocumentUrl = "https://example.com/kyc/khalid-id.jpg",
            VerificationStatus = VerificationStatus.Approved, VerificationReviewedAtUtc = DateTime.UtcNow.AddDays(-60),
            IsApproved = true, IsOnline = true, CancellationPolicy = CancellationPolicy.Flexible,
            PayoutIban = "SA4420000001234567891234", PayoutBankName = "Saudi National Bank",
            AverageRating = 4.6, ReviewCount = 8, CompletedBookingsCount = 15
        };

        db.Providers.AddRange(provider1, provider2);
        await db.SaveChangesAsync();

        db.SitterServices.AddRange(
            new SitterService { ProviderId = provider1.Id, ServiceCategoryId = boarding.Id, Rate = 120m, ExtraPetFee = 40m },
            new SitterService { ProviderId = provider1.Id, ServiceCategoryId = dayCare.Id, Rate = 60m, ExtraPetFee = 20m },
            new SitterService { ProviderId = provider2.Id, ServiceCategoryId = walking.Id, Rate = 35m, ExtraPetFee = 10m },
            new SitterService { ProviderId = provider2.Id, ServiceCategoryId = dropIn.Id, Rate = 25m, ExtraPetFee = 10m });

        db.ProviderHomePhotos.AddRange(
            new ProviderHomePhoto { ProviderId = provider1.Id, PhotoUrl = "https://example.com/homes/nora-garden.jpg", SortOrder = 1 },
            new ProviderHomePhoto { ProviderId = provider1.Id, PhotoUrl = "https://example.com/homes/nora-living-room.jpg", SortOrder = 2 });

        await db.SaveChangesAsync();

        // --- A demo completed booking so reviews/report-cards have data to show ---
        var demoBooking = new Booking
        {
            CustomerId = customer1.Id,
            ProviderId = provider1.Id,
            ServiceCategoryId = boarding.Id,
            Status = BookingStatus.Completed,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10)),
            EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-7)),
            DurationUnits = 3,
            OwnerNotes = "Luna needs a walk twice a day.",
            BaseRate = 360m, ExtraPetFeeTotal = 0m, SubTotal = 360m,
            PlatformCommissionRate = 0.15m, PlatformCommissionAmount = 54m,
            VatRate = 0.15m, VatAmount = 54m, TotalAmount = 414m, SitterPayoutAmount = 306m,
            RequestedAtUtc = DateTime.UtcNow.AddDays(-14),
            RespondedAtUtc = DateTime.UtcNow.AddDays(-13),
            ConfirmedAtUtc = DateTime.UtcNow.AddDays(-13),
            StartedAtUtc = DateTime.UtcNow.AddDays(-10),
            CompletedAtUtc = DateTime.UtcNow.AddDays(-7),
            BookingPets = new List<BookingPet> { new() { PetId = petLuna.Id } }
        };
        db.Bookings.Add(demoBooking);
        await db.SaveChangesAsync();

        db.Payments.Add(new Payment
        {
            BookingId = demoBooking.Id, Amount = 414m, Status = PaymentStatus.Captured,
            PaymentMethodToken = "mock_tok_demo", GatewayTransactionId = "MOCK-AUTH-demo", GatewayProvider = "mock",
            AuthorizedAtUtc = DateTime.UtcNow.AddDays(-13), CapturedAtUtc = DateTime.UtcNow.AddDays(-13)
        });

        db.BookingReportCards.Add(new BookingReportCard
        {
            BookingId = demoBooking.Id, IsCheckEvent = false,
            PhotoUrl = "https://example.com/reports/luna-day1.jpg",
            Notes = "Luna had a great first day, ate well and played in the garden.",
            CreatedAtUtc = DateTime.UtcNow.AddDays(-10)
        });

        db.Reviews.Add(new Review
        {
            BookingId = demoBooking.Id, CustomerId = customer1.Id, ProviderId = provider1.Id,
            Rating = 5, Comment = "Nora took amazing care of Luna. Highly recommend!",
            ProviderReply = "Thank you Sara, Luna is always welcome!"
        });

        db.Payouts.Add(new Payout
        {
            ProviderId = provider1.Id, BookingId = demoBooking.Id, Amount = 306m,
            DestinationIban = provider1.PayoutIban, Status = PayoutStatus.Paid,
            Reference = "DEMO-SETTLEMENT-001", SettledAtUtc = DateTime.UtcNow.AddDays(-5)
        });

        await db.SaveChangesAsync();
    }
}
