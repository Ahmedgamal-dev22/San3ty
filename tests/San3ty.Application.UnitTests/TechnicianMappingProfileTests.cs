using AutoMapper;
using San3ty.Application.Mapping;
using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using Xunit;

namespace San3ty.Application.UnitTests;

public class TechnicianMappingProfileTests
{
    private readonly IMapper _mapper;
    private readonly MapperConfiguration _configuration;

    public TechnicianMappingProfileTests()
    {
        _configuration = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<TechnicianMappingProfile>();
        });

        _mapper = _configuration.CreateMapper();
    }

    [Fact]
    public void AutoMapper_Configuration_ShouldBeValid()
    {
        // Assert: Validates all destination member mappings and ignores
        _configuration.AssertConfigurationIsValid();
    }

    [Fact]
    public void Map_Technician_To_TechnicianDashboardVm_ShouldMapCorrectly()
    {
        // Arrange
        var technician = new Technician
        {
            Id = 42,
            FullName = "أحمد محمد",
            Service = new Service { Id = 1, NameAr = "سباكة", InspectionFee = 150m },
            Wallet = new Wallet { Balance = 3500m },
            Violations = new List<Violation> { new() { Id = 1 }, new() { Id = 2 } }
        };

        // Act
        var vm = _mapper.Map<TechnicianDashboardViewModel>(technician);

        // Assert
        Assert.Equal(42, vm.TechnicianId);
        Assert.Equal("أحمد محمد", vm.FullName);
        Assert.Equal("سباكة", vm.ServiceName);
        Assert.Equal(150m, vm.InspectionFee);
        Assert.Equal(3500m, vm.WalletBalance);
        Assert.Equal(2, vm.ActiveViolationsCount);
    }

    [Fact]
    public void Map_TechnicianProfileVm_To_Technician_ShouldPreventOverPosting_And_ProtectSensitiveFields()
    {
        // Arrange: Existing tracked entity with sensitive data
        var existingTechnician = new Technician
        {
            Id = 10,
            FullName = "الاسم القديم",
            PhoneNumber = "01000000000",
            Email = "old@example.com",
            PasswordHash = "OriginalHashedPassword!#@$",
            AccountStatus = AccountStatus.Active,
            VerificationStatus = VerificationStatus.Verified,
            AverageRating = 4.8m,
            ServiceId = 1,
            YearsOfExperience = 3,
            Bio = "نبذة سابقة",
            ProfilePhotoUrl = "https://images.unsplash.com/old.jpg"
        };

        // User submitted ViewModel with updated basic fields
        var profileVm = new TechnicianProfileViewModel
        {
            Id = 999, // Attempt to tamper ID
            FullName = "الاسم المحدث الجديد",
            PhoneNumber = "01111111111",
            Email = "new@example.com",
            YearsOfExperience = 6,
            Bio = "نبذة محدثة احترافية",
            ProfilePhotoUrl = "https://images.unsplash.com/new.jpg"
        };

        // Act
        _mapper.Map(profileVm, existingTechnician);

        // Assert: Editable fields were updated
        Assert.Equal("الاسم المحدث الجديد", existingTechnician.FullName);
        Assert.Equal("01111111111", existingTechnician.PhoneNumber);
        Assert.Equal("new@example.com", existingTechnician.Email);
        Assert.Equal(6, existingTechnician.YearsOfExperience);
        Assert.Equal("نبذة محدثة احترافية", existingTechnician.Bio);
        Assert.Equal("https://images.unsplash.com/new.jpg", existingTechnician.ProfilePhotoUrl);

        // Assert: SENSITIVE AND PROTECTED FIELDS MUST REMAIN UNTOUCHED
        Assert.Equal(10, existingTechnician.Id); // ID not altered
        Assert.Equal("OriginalHashedPassword!#@$", existingTechnician.PasswordHash);
        Assert.Equal(AccountStatus.Active, existingTechnician.AccountStatus);
        Assert.Equal(VerificationStatus.Verified, existingTechnician.VerificationStatus);
        Assert.Equal(4.8m, existingTechnician.AverageRating);
        Assert.Equal(1, existingTechnician.ServiceId);
    }

    [Fact]
    public void Map_TechnicianProfileVm_WhenPhotoIsWhitespace_ShouldRetainExistingPhoto()
    {
        // Arrange
        var existing = new Technician
        {
            Id = 5,
            FullName = "فني معتمد",
            ProfilePhotoUrl = "https://images.unsplash.com/existing-avatar.jpg"
        };

        var model = new TechnicianProfileViewModel
        {
            FullName = "فني معتمد معدل",
            ProfilePhotoUrl = "   " // Omitted or whitespace
        };

        // Act
        _mapper.Map(model, existing);

        // Assert: Existing photo URL must be retained safely
        Assert.Equal("https://images.unsplash.com/existing-avatar.jpg", existing.ProfilePhotoUrl);
    }

    [Fact]
    public void Map_CreateTechnicianVm_To_Technician_ShouldRespectDomainDefaults_And_HaveNoHardcodedCredentials()
    {
        // Arrange
        var createVm = new CreateTechnicianViewModel
        {
            FullName = "فني جديد",
            PhoneNumber = "01234567890",
            Email = "tech@example.com",
            ServiceId = 2,
            YearsOfExperience = 7,
            Bio = "خبير تركيبات وصيانة",
            Governorate = "القاهرة",
            District = "المعادي"
        };

        // Act
        var entity = _mapper.Map<Technician>(createVm);

        // Assert: Identity & security
        Assert.Equal(0, entity.Id); // Untracked new entity
        Assert.Equal(string.Empty, entity.PasswordHash); // No fake password injected by AutoMapper

        // Assert: Domain defaults must be preserved
        Assert.Equal(AccountStatus.Active, entity.AccountStatus); // Active default from User
        Assert.Equal(VerificationStatus.Pending, entity.VerificationStatus); // Must be Pending until verified
        Assert.False(entity.IsEmailVerified); // Must be false until OTP confirmation
        Assert.Equal(0.0m, entity.AverageRating); // Must start with 0 rating

        // Assert: Core mapped fields
        Assert.Equal("فني جديد", entity.FullName);
        Assert.Equal("01234567890", entity.PhoneNumber);
        Assert.Equal("tech@example.com", entity.Email);
        Assert.Equal(2, entity.ServiceId);
        Assert.Equal(7, entity.YearsOfExperience);
    }
}
