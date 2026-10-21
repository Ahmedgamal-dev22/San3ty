using San3ty.Domain.Entities;
using San3ty.Domain.Enums;

namespace San3ty.Infrastructure.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext context)
    {
        if (context.Services.Any()) return;

        // 1. Services
        var plumbing = new Service
        {
            NameAr = "سباكة وصيانة صحية",
            NameEn = "plumbing",
            IconName = "plumbing",
            InspectionFee = 150m,
            IsActive = true
        };

        var electrical = new Service
        {
            NameAr = "كهرباء وتأسيس",
            NameEn = "electrical",
            IconName = "bolt",
            InspectionFee = 150m,
            IsActive = true
        };

        var acRepair = new Service
        {
            NameAr = "تكييف وتبريد",
            NameEn = "ac-repair",
            IconName = "ac_unit",
            InspectionFee = 200m,
            IsActive = true
        };

        var carpentry = new Service
        {
            NameAr = "نجارة وتركيبات",
            NameEn = "carpentry",
            IconName = "carpenter",
            InspectionFee = 120m,
            IsActive = true
        };

        context.Services.AddRange(plumbing, electrical, acRepair, carpentry);
        context.SaveChanges();

        // 2. Customers
        var customer1 = new Customer
        {
            FullName = "م/ كريم عبد العزيز",
            PhoneNumber = "01012345678",
            Email = "karim@example.com",
            PasswordHash = "hashed_pw",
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
            PasswordHash = "hashed_pw",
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
            PasswordHash = "hashed_pw",
            AccountStatus = AccountStatus.Active,
            IsEmailVerified = true,
            Governorate = "الجيزة",
            District = "الدقي",
            AddressDetails = "شارع مصدق - برج الأطباء - الدور 6",
            TermsAcceptedAt = DateTime.UtcNow.AddMonths(-3)
        };

        context.Customers.AddRange(customer1, customer2, customer3);
        context.SaveChanges();

        // 3. Technicians
        var tech1 = new Technician
        {
            FullName = "الأسطى أحمد إبراهيم",
            PhoneNumber = "01099887766",
            Email = "ahmed.plumber@san3ty.eg",
            PasswordHash = "hashed_pw",
            AccountStatus = AccountStatus.Active,
            IsEmailVerified = true,
            Service = plumbing,
            YearsOfExperience = 12,
            Bio = "فني سباكة معتمد خبرة أكثر من 12 سنة في تشطيب وتأسيس وصيانة شبكات السباكة، كشف ومعالجة تسريبات المياه بدون تكسير بأحدث الأجهزة الإلكترونية وتركيب أطقم الحمامات والمطابخ.",
            ProfilePhotoUrl = "https://images.unsplash.com/photo-1540569014015-19a7be504e3a?auto=format&fit=crop&q=80&w=300",
            VerificationStatus = VerificationStatus.Verified,
            AverageRating = 4.9m
        };

        var tech2 = new Technician
        {
            FullName = "الأسطى محمود صابر",
            PhoneNumber = "01188776655",
            Email = "mahmoud.electric@san3ty.eg",
            PasswordHash = "hashed_pw",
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
            PasswordHash = "hashed_pw",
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
        context.SaveChanges();

        // 4. Wallets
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
        context.SaveChanges();

        // 5. Service Areas for Tech 1
        context.ServiceAreas.AddRange(
            new ServiceArea { Technician = tech1, Governorate = "القاهرة", District = "مدينة نصر" },
            new ServiceArea { Technician = tech1, Governorate = "القاهرة", District = "التجمع الخامس" },
            new ServiceArea { Technician = tech1, Governorate = "القاهرة", District = "مصر الجديدة" },
            new ServiceArea { Technician = tech1, Governorate = "القاهرة", District = "المعادي" }
        );

        // 6. Availability Slots for Tech 1
        var today = DateTime.UtcNow.Date;
        context.AvailabilitySlots.AddRange(
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddHours(10), EndTime = today.AddHours(13), SlotType = SlotType.Available },
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddHours(14), EndTime = today.AddHours(17), SlotType = SlotType.Available },
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddHours(18), EndTime = today.AddHours(21), SlotType = SlotType.Available },
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddDays(1).AddHours(10), EndTime = today.AddDays(1).AddHours(13), SlotType = SlotType.Available },
            new AvailabilitySlot { Technician = tech1, StartTime = today.AddDays(1).AddHours(14), EndTime = today.AddDays(1).AddHours(17), SlotType = SlotType.Blocked, Reason = "مشوار خارجي شخصي" }
        );

        // 7. Bookings for Tech 1 (Ahmed Ibrahim)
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
            CreatedAt = DateTime.UtcNow.AddHours(-3),
            PreferredDate = today,
            PreferredTimeSlot = TimeSlot.Morning,
            ConfirmedDateTime = today.AddHours(10),
            Status = BookingStatus.InProgress,
            DepositAmount = 150m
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
            CreatedAt = DateTime.UtcNow.AddMinutes(-45),
            PreferredDate = today.AddDays(1),
            PreferredTimeSlot = TimeSlot.Afternoon,
            Status = BookingStatus.Pending,
            DepositAmount = 150m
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
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            PreferredDate = today,
            PreferredTimeSlot = TimeSlot.Evening,
            ConfirmedDateTime = today.AddHours(18),
            Status = BookingStatus.Confirmed,
            DepositAmount = 150m
        };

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
            CreatedAt = DateTime.UtcNow.AddDays(-4),
            PreferredDate = today.AddDays(-3),
            PreferredTimeSlot = TimeSlot.Morning,
            ConfirmedDateTime = today.AddDays(-3).AddHours(10),
            Status = BookingStatus.Completed,
            DepositAmount = 150m,
            CompletedAt = DateTime.UtcNow.AddDays(-3)
        };

        context.Bookings.AddRange(booking1, booking2, booking3, booking4);
        context.SaveChanges();

        // 8. Extra Cost Request on Booking 1
        context.ExtraCostRequests.Add(new ExtraCostRequest
        {
            Booking = booking1,
            Description = "تغيير محبس دفن نحاسي إيطالي متآكل بالكامل وسيفون حوض نيكل أصلي",
            Amount = 350.00m,
            ImageUrl = "https://images.unsplash.com/photo-1585704032915-c3400ca199e7?auto=format&fit=crop&q=80&w=300",
            Status = ExtraCostStatus.Pending,
            RequestedAt = DateTime.UtcNow.AddMinutes(-30)
        });

        // 9. Invoice for Booking 4
        var invoice4 = new Invoice
        {
            Booking = booking4,
            InspectionFee = 150m,
            RepairCost = 450m,
            TotalAmount = 850m,
            DepositPaid = 150m,
            ExtraCostPaid = 0m,
            RemainingAmount = 700m,
            CommissionRate = 0.15m,
            CommissionAmount = 127.50m,
            NetToTechnician = 722.50m,
            TechnicalNotes = "تم التأسيس واختبار ضغط المياه والتحقق من عدم وجود أي تسريب لمدة 20 دقيقة.",
            PaymentStatus = InvoicePaymentStatus.Paid,
            IssuedAt = DateTime.UtcNow.AddDays(-3)
        };
        context.Invoices.Add(invoice4);
        context.SaveChanges();

        context.InvoiceItems.AddRange(
            new InvoiceItem { Invoice = invoice4, ItemType = ItemType.InspectionFee, Description = "رسوم الكشف والمعاينة الموحدة", Amount = 150m },
            new InvoiceItem { Invoice = invoice4, ItemType = ItemType.Repair, Description = "مصنعية تأسيس وتوصيل خط الفلتر واختبار الضغط", Amount = 450m },
            new InvoiceItem { Invoice = invoice4, ItemType = ItemType.SparePart, Description = "محبس نحاس 3/4 بوصة ووصلات ضغط عالي", Amount = 250m }
        );

        // 10. Reviews for Tech 1
        context.Reviews.AddRange(
            new Review
            {
                Booking = booking4,
                Customer = customer1,
                Technician = tech1,
                Rating = 5,
                Comment = "ما شاء الله على الأسطى أحمد، فنان في شغله ومحترم جداً وجاء في الميعاد بالظبط ونضف مكانه بعد ما خلص.",
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            },
            new Review
            {
                Booking = booking3,
                Customer = customer2,
                Technician = tech1,
                Rating = 5,
                Comment = "شغل نضيف جداً وسريع وخبرته واضحة من أول دقيقة. أنصح بالتعامل معاه بشدة.",
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            },
            new Review
            {
                Booking = booking2,
                Customer = customer3,
                Technician = tech1,
                Rating = 4,
                Comment = "فني ممتاز وحل مشكلة تسريب كانت مدوخانا بقالها أسبوعين.",
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            }
        );

        // 11. Transactions & Withdrawals for Tech 1
        context.FinancialTransactions.AddRange(
            new FinancialTransaction
            {
                Wallet = wallet1,
                TransactionType = TransactionType.TechnicianEarning,
                Amount = 722.50m,
                BookingId = booking4.Id,
                Description = "صافي أرباح طلب الصيانة #ORD-5190 بعد خصم عمولة المنصة 15%",
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            },
            new FinancialTransaction
            {
                Wallet = wallet1,
                TransactionType = TransactionType.TechnicianEarning,
                Amount = 510.00m,
                Description = "صافي أرباح طلب صيانة مكتمل سابق #ORD-4920",
                CreatedAt = DateTime.UtcNow.AddDays(-7)
            },
            new FinancialTransaction
            {
                Wallet = wallet1,
                TransactionType = TransactionType.Withdrawal,
                Amount = 2000.00m,
                Description = "سحب أرباح لحساب فودافون كاش",
                CreatedAt = DateTime.UtcNow.AddDays(-12)
            }
        );

        context.WithdrawalRequests.AddRange(
            new WithdrawalRequest
            {
                Wallet = wallet1,
                Amount = 1500m,
                Status = WithdrawalStatus.Pending,
                RequestedAt = DateTime.UtcNow.AddHours(-5)
            },
            new WithdrawalRequest
            {
                Wallet = wallet1,
                Amount = 2000m,
                Status = WithdrawalStatus.Approved,
                RequestedAt = DateTime.UtcNow.AddDays(-12),
                ReviewedAt = DateTime.UtcNow.AddDays(-11)
            }
        );

        // 12. Commission Setting
        context.CommissionSettings.Add(new CommissionSetting
        {
            Rate = 0.15m,
            EffectiveFrom = DateTime.UtcNow.AddYears(-1),
            ChangedByAdminId = 999
        });

        context.SaveChanges();
    }
}
