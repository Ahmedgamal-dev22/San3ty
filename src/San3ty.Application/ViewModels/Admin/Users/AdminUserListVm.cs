using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Admin;

public class AdminUserListVm
{
    public string? SearchQuery { get; set; }
    public string? SelectedRole { get; set; } // "All" | "Customer" | "Technician" | "Admin"
    public AccountStatus? SelectedStatus { get; set; }
    public List<AdminUserItemVm> Users { get; set; } = [];
    public int TotalCount { get; set; }
    public int ActiveCount { get; set; }
    public int SuspendedCount { get; set; }
}

public class AdminUserItemVm
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "Customer"; // "Customer" | "Technician" | "Admin"
    public AccountStatus AccountStatus { get; set; }
    public bool IsEmailVerified { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ViolationsCount { get; set; }
    public int BookingsCount { get; set; }
}

public class UserStatusChangeInputVm
{
    [Required]
    public int UserId { get; set; }

    [Required]
    public AccountStatus NewStatus { get; set; }

    public string? Reason { get; set; }
}

