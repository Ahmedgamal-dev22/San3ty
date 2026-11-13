using AutoMapper;
using San3ty.Application.Mapping;
using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using Xunit;

namespace San3ty.Application.UnitTests;

public class AdminMappingProfileTests
{
    private readonly IMapper _mapper;
    private readonly MapperConfiguration _configuration;

    public AdminMappingProfileTests()
    {
        _configuration = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AdminMappingProfile>();
        });

        _mapper = _configuration.CreateMapper();
    }

    [Fact]
    public void AutoMapper_Configuration_ShouldBeValid()
    {
        _configuration.AssertConfigurationIsValid();
    }

    [Fact]
    public void Map_Technician_To_AdminTechnicianItemVm_ShouldMapCorrectly()
    {
        var technician = new Technician
        {
            Id = 5,
            FullName = "محمود حسن",
            PhoneNumber = "01012345678",
            Email = "mahmoud@test.com",
            Service = new Service { Id = 1, NameAr = "سباكة" },
            YearsOfExperience = 8,
            VerificationStatus = VerificationStatus.Pending,
            AccountStatus = AccountStatus.Active,
            AverageRating = 4.8m,
            Documents = new List<TechnicianDocument>
            {
                new() { Id = 1, DocumentType = DocumentType.NationalId }
            }
        };

        var vm = _mapper.Map<AdminTechnicianItemViewModel>(technician);

        Assert.Equal(5, vm.TechnicianId);
        Assert.Equal("محمود حسن", vm.FullName);
        Assert.Equal("سباكة", vm.ServiceName);
        Assert.Equal(1, vm.DocumentsCount);
    }

    [Fact]
    public void Map_Complaint_To_AdminComplaintItemVm_ShouldMapCorrectly()
    {
        var complaint = new Complaint
        {
            Id = 10,
            BookingId = 101,
            Booking = new Booking { Id = 101, OrderNumber = "BK-101" },
            Customer = new Customer { FullName = "أحمد خالد", PhoneNumber = "01122334455" },
            Technician = new Technician { FullName = "سعيد علي", PhoneNumber = "01233445566" },
            ComplaintType = "تأخير غير مبرر",
            Details = "الفني تأخر ساعتين",
            Severity = Severity.Severe,
            Status = ComplaintStatus.Open
        };

        var vm = _mapper.Map<AdminComplaintItemViewModel>(complaint);

        Assert.Equal(10, vm.Id);
        Assert.Equal("BK-101", vm.OrderNumber);
        Assert.Equal("أحمد خالد", vm.CustomerName);
        Assert.Equal("سعيد علي", vm.TechnicianName);
        Assert.Equal(Severity.Severe, vm.Severity);
    }
}
