namespace CupidLearn.Web.Models;

public class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int TotalLevels { get; set; }
    public int TotalActivityTypes { get; set; }
    public List<string> Languages { get; set; } = [];
    public List<DashboardUserRow> RecentUsers { get; set; } = [];
    public string? Error { get; set; }
}

public class DashboardUserRow
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
