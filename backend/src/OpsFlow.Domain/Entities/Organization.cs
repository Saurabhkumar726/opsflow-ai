using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class Organization : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string TimeZone { get; set; } = "UTC";
    public string Currency { get; set; } = "USD";
    public string Language { get; set; } = "en-US";
    public bool IsActive { get; set; } = true;

    public ICollection<Department> Departments { get; set; } = new List<Department>();
    public ICollection<Team> Teams { get; set; } = new List<Team>();
    public ICollection<User> Users { get; set; } = new List<User>();
}
