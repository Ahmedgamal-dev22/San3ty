using Microsoft.AspNetCore.Identity;

namespace San3ty.Domain.Entities.Models;

/// <summary>
/// ApplicationUser extends IdentityUser to store system user credentials,
/// roles, and custom metadata, adhering to the DEPI Course Identity Specification.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string UserType { get; set; } = "Client"; // Client, Provider, Admin
    
    // Optional linkage to existing domain profile models
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public int? TechnicianId { get; set; }
    public Technician? Technician { get; set; }
}
