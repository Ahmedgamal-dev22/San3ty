using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;

namespace San3ty.Infrastructure.Data;

// بذر وتهيئة البيانات الأولية لقاعدة البيانات (حسابات الفنيين والعملاء التجريبية وتخصصات الصيانة ونسبة العمولة)
public static class DbSeeder
{
    // =========================================================================
    // Private Constants
    // =========================================================================
    private const decimal DefaultCommissionRate = 0.15m;     // عمولة المنصة الرسمية 15%
    private const decimal DefaultInspectionDeposit = 150m;   // عربون الكشف الموحد 150 ج.م

    // كلمة المرور الافتراضية الموحدة لكافة الحسابات التجريبية في المنظومة: Test@1234
    private const string DefaultPassword = "Test@1234";

    public static void Seed(AppDbContext context, bool includeDemoData)
    {
        SeedReferenceData(context, includeDemoData);

        if (includeDemoData)
        {
            SeedDemoData(context);
        }
    }

    private static void SeedReferenceData(AppDbContext context, bool includeDemoData)
    {
        using var transaction = context.Database.IsRelational() ? context.Database.BeginTransaction() : null;

        // 1. Seed System Admin reference row if not present (needed for ChangedByAdminId FK)
        int adminId;
        var existingAdmin = context.Admins.FirstOrDefault();
        if (existingAdmin == null)
        {
            var admin = new Admin
            {
                FullName = "مدير النظام",
                PhoneNumber = "01000000000",
                Email = "admin@san3ty.eg",
                PasswordHash = includeDemoData ? HashPassword(DefaultPassword) : string.Empty,
                AccountStatus = AccountStatus.Active,
                IsEmailVerified = includeDemoData,
                CreatedAt = DateTime.UtcNow.AddYears(-1)
            };
            context.Admins.Add(admin);
            context.SaveChanges();
            adminId = admin.Id;
        }
        else
        {
            adminId = existingAdmin.Id;
        }

        // 2. Services
        if (!context.Services.Any())
        {
            context.Services.AddRange(
                new Service
                {
                    NameAr = "سباكة وصيانة صحية",
                    NameEn = "plumbing",
                    IconName = "plumbing",
                    InspectionFee = DefaultInspectionDeposit,
                    IsActive = true
                },
                new Service
                {
                    NameAr = "كهرباء وتأسيس",
                    NameEn = "electrical",
                    IconName = "bolt",
                    InspectionFee = DefaultInspectionDeposit,
                    IsActive = true
                },
                new Service
                {
                    NameAr = "تكييف وتبريد",
                    NameEn = "ac-repair",
                    IconName = "ac_unit",
                    InspectionFee = 200m,
                    IsActive = true
                },
                new Service
                {
                    NameAr = "نجارة وتركيبات",
                    NameEn = "carpentry",
                    IconName = "carpenter",
                    InspectionFee = 120m,
                    IsActive = true
                }
            );
        }

        // 3. Commission Setting (uses adminId and DefaultCommissionRate)
        if (!context.CommissionSettings.Any())
        {
            context.CommissionSettings.Add(new CommissionSetting
            {
                Rate = DefaultCommissionRate,
                EffectiveFrom = DateTime.UtcNow.AddYears(-1),
                ChangedByAdminId = adminId
            });
        }

        context.SaveChanges();
        transaction?.Commit();
    }

    private static void SeedDemoData(AppDbContext context)
    {
        // Idempotency check: don't re-seed demo data if customers or technicians already exist
        if (context.Customers.Any() || context.Technicians.Any())
        {
            return;
        }

        using var transaction = context.Database.IsRelational() ? context.Database.BeginTransaction() : null;

        var plumbing = context.Services.FirstOrDefault(s => s.NameEn == "plumbing");
        var electrical = context.Services.FirstOrDefault(s => s.NameEn == "electrical");
        var acRepair = context.Services.FirstOrDefault(s => s.NameEn == "ac-repair");

        var hashedDemoPassword = HashPassword(DefaultPassword);

        // 1. Customers
        var customer1 = new Customer
        {
            FullName = "م/ كريم عبد العزيز",
            PhoneNumber = "01012345678",
            Email = "karim@example.com",
            PasswordHash = hashedDemoPassword,
            AccountStatus = AccountStatus.Active,
            IsEmailVerified = true,
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع عباس العقاد - عمارة 15 - الدور 4 - شقة 12",
            TermsAcceptedAt = DateTime.UtcNow.AddMonths(-2)
        };

        var customer2 = new Customer
        {
            FullName = "د/ سارة ممدوح",
            PhoneNumber = "01123456789",
            Email = "sara@example.com",
            PasswordHash = hashedDemoPassword,
            AccountStatus = AccountStatus.Active,
            IsEmailVerified = true,
            Governorate = "القاهرة",
            District = "التجمع الخامس",
            AddressDetails = "حي النرجس - فيلا 42 شارع التسعين الشمالي",
            TermsAcceptedAt = DateTime.UtcNow.AddMonths(-1)
        };

        var customer3 = new Customer
        {
            FullName = "أ/ عمر فاروق",
            PhoneNumber = "01234567890",
            Email = "omar@example.com",
            PasswordHash = hashedDemoPassword,
            AccountStatus = AccountStatus.Active,
            IsEmailVerified = true,
            Governorate = "الجيزة",
            District = "الدقي",
            AddressDetails = "شارع مصدق - برج الأطباء - الدور 6",
            TermsAcceptedAt = DateTime.UtcNow.AddMonths(-3)
        };

        context.Customers.AddRange(customer1, customer2, customer3);

        // 2. Technicians
        var tech1 = new Technician
        {
            FullName = "الأسطى أحمد إبراهيم",
            PhoneNumber = "01099887766",
            Email = "ahmed.plumber@san3ty.eg",
            PasswordHash = hashedDemoPassword,
            AccountStatus = AccountStatus.Active,
            IsEmailVerified = true,
            Service = plumbing,
            YearsOfExperience = 12,
            Bio = "فني سباكة معتمد خبرة أكثر من 12 سنة في تشطيب وتأسيس وصيانة شبكات السباكة، كشف ومعالجة تسريبات المياه بدون تكسير بأحدث الأجهزة الإلكترونية وتركيب أطقم الحمامات والمطابخ.",
            ProfilePhotoUrl = "https://images.unsplash.com/photo-1540569014015-19a7be504e3a?auto=format&fit=crop&q=80&w=300",
            VerificationStatus = VerificationStatus.Verified,
            AverageRating = 0m // Will be calculated dynamically from seeded reviews
        };

        var tech2 = new Technician
        {
            FullName = "الأسطى محمود صابر",
            PhoneNumber = "01188776655",
            Email = "mahmoud.electric@san3ty.eg",
            PasswordHash = hashedDemoPassword,
            AccountStatus = AccountStatus.Active,
            IsEmailVerified = true,
            Service = electrical,
            YearsOfExperience = 9,
            Bio = "كهربائي محترف متخصص في صيانة وتأسيس شبكات الكهرباء والإنارة الحديثة ولوحات التوزيع وحل أعطال الشورت بأمان تام.",
            ProfilePhotoUrl = "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&q=80&w=300",
            VerificationStatus = VerificationStatus.Verified,
            AverageRating = 4.8m
        };

        var tech3 = new Technician
        {
            FullName = "الأسطى حسام حسن",
            PhoneNumber = "01277665544",
            Email = "hossam.ac@san3ty.eg",
            PasswordHash = hashedDemoPassword,
            AccountStatus = AccountStatus.Active,
            IsEmailVerified = true,
            Service = acRepair,
            YearsOfExperience = 7,
            Bio = "فني تكييف وتبريد معتمد، صيانة دورية وشحن فريون أصلي وفك وتركيب ومعالجة مشاكل تنقيط المياه وضعف التبريد.",
            ProfilePhotoUrl = "https://images.unsplash.com/photo-1500648767791-00dcc994a43e?auto=format&fit=crop&q=80&w=300",
            VerificationStatus = VerificationStatus.Verified,
            AverageRating = 4.7m
        };

        context.Technicians.AddRange(tech1, tech2, tech3);

        // 3. Wallets (Balances set to match FinancialTransactions)
        var wallet1 = new Wallet
        {
            Technician = tech1,
            Balance = 4250.00m,
            UpdatedAt = DateTime.UtcNow
        };

        var wallet2 = new Wallet
        {
            Technician = tech2,
            Balance = 2800.00m,
            UpdatedAt = DateTime.UtcNow
        };

        var wallet3 = new Wallet
        {
            Technician = tech3,
            Balance = 1950.00m,
            UpdatedAt = DateTime.UtcNow
        };

        context.Wallets.AddRange(wallet1, wallet2, wallet3);

        // 4. Service Areas for Tech 1
        context.ServiceAreas.AddRange(
            new ServiceArea { Technician = tech1, Governorate = "القاهرة", District = "مدينة نصر" },
            new ServiceArea { Technician = tech1, Governorate = "القاهرة", District = "التجمع الخامس" },
            new ServiceArea { Technician = tech1, Governorate = "القاهرة", District = "مصر الجديدة" },
            new ServiceArea { Technician = tech1, Governorate = "القاهرة", District = "المعادي" }
        );

        // 5. Availability Slots for Tech 1
        var today = DateTime.UtcNow.Date;
        context.AvailabilitySlots.AddRange(
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddHours(10), EndTime = today.AddHours(13), SlotType = SlotType.Available },
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddHours(14), EndTime = today.AddHours(17), SlotType = SlotType.Available },
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddHours(18), EndTime = today.AddHours(21), SlotType = SlotType.Available },
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddDays(1).AddHours(10), EndTime = today.AddDays(1).AddHours(13), SlotType = SlotType.Available },
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddDays(1).AddHours(14), EndTime = today.AddDays(1).AddHours(17), SlotType = SlotType.Blocked, Reason = "مشوار خارجي شخصي" }
        );

        // 6. Bookings for Tech 1 (including at least 3 Completed bookings for reviews)
        var booking1 = new Booking
        {
            OrderNumber = "ORD-7721",
            Customer = customer1,
            Technician = tech1,
            Service = plumbing,
            ProblemDescription = "تسريب مياه حاد تحت حوض المطبخ مع ضعف شديد في ضغط المياه في الحمام الرئيسي.",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع عباس العقاد - عمارة 15 - الدور 4 - شقة 12",
            Latitude = 30.0561,
            Longitude = 31.3301,
            CreatedAt = DateTime.UtcNow.AddHours(-3),
            PreferredDate = today,
            PreferredTimeSlot = TimeSlot.Morning,
            ConfirmedDateTime = today.AddHours(10),
            Status = BookingStatus.InProgress,
            DepositAmount = DefaultInspectionDeposit
        };

        var booking2 = new Booking
        {
            OrderNumber = "ORD-8842",
            Customer = customer2,
            Technician = tech1,
            Service = plumbing,
            ProblemDescription = "تركيب خلاط دش جروهي جديد وتغيير جلدة السيفون الداخلي لمعالجة صوت التسريب.",
            Governorate = "القاهرة",
            District = "التجمع الخامس",
            AddressDetails = "حي النرجس - فيلا 42 شارع التسعين الشمالي",
            Latitude = 30.0074,
            Longitude = 31.4296,
            CreatedAt = DateTime.UtcNow.AddMinutes(-45),
            PreferredDate = today.AddDays(1),
            PreferredTimeSlot = TimeSlot.Afternoon,
            Status = BookingStatus.Pending,
            DepositAmount = DefaultInspectionDeposit
        };

        var booking3 = new Booking
        {
            OrderNumber = "ORD-6510",
            Customer = customer3,
            Technician = tech1,
            Service = plumbing,
            ProblemDescription = "صيانة انسداد في ماسورة الصرف الخارجية ومراجعة عزل أرضية الحمام.",
            Governorate = "الجيزة",
            District = "الدقي",
            AddressDetails = "شارع مصدق - برج الأطباء - الدور 6",
            Latitude = 30.0385,
            Longitude = 31.2120,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            PreferredDate = today,
            PreferredTimeSlot = TimeSlot.Evening,
            ConfirmedDateTime = today.AddHours(18),
            Status = BookingStatus.Confirmed,
            DepositAmount = DefaultInspectionDeposit
        };

        // Completed Booking 1 (Customer 1)
        var booking4 = new Booking
        {
            OrderNumber = "ORD-5190",
            Customer = customer1,
            Technician = tech1,
            Service = plumbing,
            ProblemDescription = "تأسيس خط فلتر مياه 7 مراحل وتركيب عداد ضغط مع صيانة محبس العمومي.",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع عباس العقاد - عمارة 15",
            Latitude = 30.0561,
            Longitude = 31.3301,
            CreatedAt = DateTime.UtcNow.AddDays(-4),
            PreferredDate = today.AddDays(-3),
            PreferredTimeSlot = TimeSlot.Morning,
            ConfirmedDateTime = today.AddDays(-3).AddHours(10),
            Status = BookingStatus.Completed,
            DepositAmount = DefaultInspectionDeposit,
            CompletedAt = DateTime.UtcNow.AddDays(-3).AddHours(2)
        };

        // Completed Booking 2 (Customer 2)
        var booking5 = new Booking
        {
            OrderNumber = "ORD-4920",
            Customer = customer2,
            Technician = tech1,
            Service = plumbing,
            ProblemDescription = "صيانة دورية وتغيير وصلات سخان المياه واستبدال محابس الزاوية التالفة.",
            Governorate = "القاهرة",
            District = "التجمع الخامس",
            AddressDetails = "حي النرجس - فيلا 42 شارع التسعين الشمالي",
            Latitude = 30.0074,
            Longitude = 31.4296,
            CreatedAt = DateTime.UtcNow.AddDays(-8),
            PreferredDate = today.AddDays(-7),
            PreferredTimeSlot = TimeSlot.Morning,
            ConfirmedDateTime = today.AddDays(-7).AddHours(11),
            Status = BookingStatus.Completed,
            DepositAmount = DefaultInspectionDeposit,
            CompletedAt = DateTime.UtcNow.AddDays(-7).AddHours(3)
        };

        // Completed Booking 3 (Customer 3)
        var booking6 = new Booking
        {
            OrderNumber = "ORD-4105",
            Customer = customer3,
            Technician = tech1,
            Service = plumbing,
            ProblemDescription = "تسليك وتطهير بلاعة المطبخ ومعالجة انسداد حوض الغسيل مع فحص شبكة الصرف.",
            Governorate = "الجيزة",
            District = "الدقي",
            AddressDetails = "شارع مصدق - برج الأطباء - الدور 6",
            Latitude = 30.0385,
            Longitude = 31.2120,
            CreatedAt = DateTime.UtcNow.AddDays(-15),
            PreferredDate = today.AddDays(-14),
            PreferredTimeSlot = TimeSlot.Afternoon,
            ConfirmedDateTime = today.AddDays(-14).AddHours(15),
            Status = BookingStatus.Completed,
            DepositAmount = DefaultInspectionDeposit,
            CompletedAt = DateTime.UtcNow.AddDays(-14).AddHours(2)
        };

        context.Bookings.AddRange(booking1, booking2, booking3, booking4, booking5, booking6);

        // 7. Extra Cost Request on Booking 1
        context.ExtraCostRequests.Add(new ExtraCostRequest
        {
            Booking = booking1,
            Description = "تغيير محبس دفن نحاسي إيطالي متآكل بالكامل وسيفون حوض نيكل أصلي",
            Amount = 350.00m,
            ImageUrl = "https://images.unsplash.com/photo-1585704032915-c3400ca199e7?auto=format&fit=crop&q=80&w=300",
            Status = ExtraCostStatus.Pending,
            RequestedAt = DateTime.UtcNow.AddMinutes(-30)
        });

        // 8. Invoice for Booking 4 (calculated from DefaultCommissionRate)
        const decimal invoiceInspectionFee = DefaultInspectionDeposit;
        const decimal invoiceRepairCost = 450m;
        const decimal invoiceSparePartsCost = 250m;
        var invoiceTotal = invoiceInspectionFee + invoiceRepairCost + invoiceSparePartsCost; // 850m
        var commissionAmount = Math.Round(invoiceTotal * DefaultCommissionRate, 2, MidpointRounding.AwayFromZero); // 127.50m
        var netToTechnician = Math.Round(invoiceTotal - commissionAmount, 2, MidpointRounding.AwayFromZero); // 722.50m

        var invoice4 = new Invoice
        {
            Booking = booking4,
            InspectionFee = invoiceInspectionFee,
            RepairCost = invoiceRepairCost,
            TotalAmount = invoiceTotal,
            DepositPaid = DefaultInspectionDeposit,
            ExtraCostPaid = 0m,
            RemainingAmount = invoiceTotal - DefaultInspectionDeposit,
            CommissionRate = DefaultCommissionRate,
            CommissionAmount = commissionAmount,
            NetToTechnician = netToTechnician,
            TechnicalNotes = "تم التأسيس واختبار ضغط المياه والتحقق من عدم وجود أي تسريب لمدة 20 دقيقة.",
            PaymentStatus = InvoicePaymentStatus.Paid,
            IssuedAt = DateTime.UtcNow.AddDays(-3)
        };
        context.Invoices.Add(invoice4);

        context.InvoiceItems.AddRange(
            new InvoiceItem { Invoice = invoice4, ItemType = ItemType.InspectionFee, Description = "رسوم الكشف والمعاينة الموحدة", Amount = invoiceInspectionFee },
            new InvoiceItem { Invoice = invoice4, ItemType = ItemType.Repair, Description = "مصنعية تأسيس وتوصيل خط الفلتر واختبار الضغط", Amount = invoiceRepairCost },
            new InvoiceItem { Invoice = invoice4, ItemType = ItemType.SparePart, Description = "محبس نحاس 3/4 بوصة ووصلات ضغط عالي", Amount = invoiceSparePartsCost }
        );

        // 9. Reviews for Tech 1 (Each review belongs to a Completed booking owned by the same Customer, with date after CompletedAt)
        var review1 = new Review
        {
            Booking = booking4,
            Customer = customer1,
            Technician = tech1,
            Rating = 5,
            Comment = "ما شاء الله على الأسطى أحمد، فنان في شغله ومحترم جداً وجاء في الميعاد بالظبط ونضف مكانه بعد ما خلص.",
            CreatedAt = booking4.CompletedAt!.Value.AddHours(3)
        };

        var review2 = new Review
        {
            Booking = booking5,
            Customer = customer2,
            Technician = tech1,
            Rating = 5,
            Comment = "شغل نضيف جداً وسريع وخبرته واضحة من أول دقيقة. أنصح بالتعامل معاه بشدة.",
            CreatedAt = booking5.CompletedAt!.Value.AddHours(4)
        };

        var review3 = new Review
        {
            Booking = booking6,
            Customer = customer3,
            Technician = tech1,
            Rating = 4,
            Comment = "فني ممتاز وحل مشكلة تسريب كانت مدوخانا بقالها أسبوعين.",
            CreatedAt = booking6.CompletedAt!.Value.AddHours(2)
        };

        var tech1Reviews = new List<Review> { review1, review2, review3 };
        context.Reviews.AddRange(tech1Reviews);

        // Calculate AverageRating dynamically from seeded reviews
        tech1.AverageRating = Math.Round((decimal)tech1Reviews.Average(r => r.Rating), 2, MidpointRounding.AwayFromZero);

        // 10. Financial Transactions (Wallet balance matches sum of transactions)
        context.FinancialTransactions.AddRange(
            // Opening balance transaction so wallet1 adds up to 4250.00m
            // Balance = 5017.50 + 722.50 + 510.00 - 2000.00 = 4250.00m
            new FinancialTransaction
            {
                Wallet = wallet1,
                TransactionType = TransactionType.TechnicianEarning,
                Amount = 5017.50m,
                Description = "رصيد افتتاحي للمحفظة / تحويل رصيد سابق",
                CreatedAt = DateTime.UtcNow.AddDays(-20)
            },
            new FinancialTransaction
            {
                Wallet = wallet1,
                TransactionType = TransactionType.TechnicianEarning,
                Amount = netToTechnician,
                Description = $"صافي أرباح طلب الصيانة #{booking4.OrderNumber} بعد خصم عمولة المنصة {DefaultCommissionRate:P0}",
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            },
            new FinancialTransaction
            {
                Wallet = wallet1,
                TransactionType = TransactionType.TechnicianEarning,
                Amount = 510.00m,
                Description = $"صافي أرباح طلب صيانة مكتمل سابق #{booking5.OrderNumber}",
                CreatedAt = DateTime.UtcNow.AddDays(-7)
            },
            new FinancialTransaction
            {
                Wallet = wallet1,
                TransactionType = TransactionType.Withdrawal,
                Amount = 2000.00m,
                Description = "سحب أرباح لحساب فودافون كاش",
                CreatedAt = DateTime.UtcNow.AddDays(-12)
            },
            // Opening transactions for wallet2 and wallet3 to match their balances
            new FinancialTransaction
            {
                Wallet = wallet2,
                TransactionType = TransactionType.TechnicianEarning,
                Amount = 2800.00m,
                Description = "رصيد افتتاحي للمحفظة / تحويل رصيد سابق",
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            },
            new FinancialTransaction
            {
                Wallet = wallet3,
                TransactionType = TransactionType.TechnicianEarning,
                Amount = 1950.00m,
                Description = "رصيد افتتاحي للمحفظة / تحويل رصيد سابق",
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            }
        );

        // 11. Withdrawal Requests for Tech 1
        var seedAdminId = context.Admins.Select(a => (int?)a.Id).FirstOrDefault();
        context.WithdrawalRequests.AddRange(
            new WithdrawalRequest
            {
                Wallet = wallet1,
                RequestReference = "WD-SEED-1001",
                Amount = 1500m,
                PayoutMethod = "InstaPay",
                PayoutAccount = "hossam.karam@instapay",
                Status = WithdrawalStatus.Pending,
                RequestedAt = DateTime.UtcNow.AddHours(-5)
            },
            new WithdrawalRequest
            {
                Wallet = wallet1,
                RequestReference = "WD-SEED-1002",
                Amount = 2000m,
                PayoutMethod = "VodafoneCash",
                PayoutAccount = "01001234567",
                Status = WithdrawalStatus.Paid,
                PayoutReference = "VF-REF-20261012-8841",
                AdminNotes = "تم التحويل وتأكيد الصرف المالي للمحفظة الإلكترونية",
                RequestedAt = DateTime.UtcNow.AddDays(-12),
                ReviewedByAdminId = seedAdminId,
                ReviewedAt = DateTime.UtcNow.AddDays(-11).AddHours(-2),
                ProcessedByAdminId = seedAdminId,
                ProcessedAt = DateTime.UtcNow.AddDays(-11).AddHours(-1),
                PaidByAdminId = seedAdminId,
                PaidAt = DateTime.UtcNow.AddDays(-11)
            }
        );

        // Single SaveChanges for all demo entities
        context.SaveChanges();
        transaction?.Commit();
    }

    private static string HashPassword(string password)
    {
        // Standard PBKDF2 (HMAC-SHA256) password hasher
        byte[] salt = "San3tyStaticSalt2026"u8.ToArray();
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations: 100_000,
            HashAlgorithmName.SHA256,
            outputLength: 32);
        return Convert.ToBase64String(hash);
    }
}
