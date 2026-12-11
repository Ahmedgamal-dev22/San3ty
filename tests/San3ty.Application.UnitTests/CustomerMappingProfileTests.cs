using AutoMapper;
using San3ty.Application.Mapping;
using San3ty.Application.ViewModels.Customer;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using Xunit;

namespace San3ty.Application.UnitTests;

public class CustomerMappingProfileTests
{
    private readonly IMapper _mapper;
    private readonly MapperConfiguration _configuration;

    public CustomerMappingProfileTests()
    {
        _configuration = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<CustomerMappingProfile>();
        });

        _mapper = _configuration.CreateMapper();
    }

    [Fact]
    public void AutoMapper_Configuration_ShouldBeValid()
    {
        _configuration.AssertConfigurationIsValid();
    }

    [Fact]
    public void Map_Service_To_ServiceCardVm_ShouldMapCorrectly()
    {
        var service = new Service
        {
            Id = 1,
            NameAr = "سباكة",
            NameEn = "plumbing",
            InspectionFee = 150m,
            Technicians = new List<Technician>
            {
                new() { VerificationStatus = VerificationStatus.Verified, AccountStatus = AccountStatus.Active },
                new() { VerificationStatus = VerificationStatus.Pending, AccountStatus = AccountStatus.Active }
            }
        };

        var vm = _mapper.Map<ServiceCardViewModel>(service);

        Assert.Equal(1, vm.Id);
        Assert.Equal("سباكة", vm.NameAr);
        Assert.Equal(150m, vm.InspectionFee);
        Assert.Equal(1, vm.AvailableTechniciansCount);
    }

    [Fact]
    public void Map_Booking_To_CustomerBookingItemVm_ShouldMapCorrectly()
    {
        var booking = new Booking
        {
            Id = 55,
            OrderNumber = "BK-55",
            Status = BookingStatus.Completed,
            DepositAmount = 150m,
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            CompletedAt = DateTime.UtcNow,
            Technician = new Technician
            {
                FullName = "الأسطى أحمد",
                Service = new Service { NameAr = "سباكة" }
            }
        };

        var vm = _mapper.Map<CustomerBookingItemViewModel>(booking);

        Assert.Equal(55, vm.BookingId);
        Assert.Equal("BK-55", vm.OrderNumber);
        Assert.Equal("الأسطى أحمد", vm.TechnicianName);
        Assert.True(vm.CanRequestWarranty);
        Assert.True(vm.CanReview);
    }
}
