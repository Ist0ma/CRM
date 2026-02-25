namespace CRM.Models;

public class Lead : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public LeadStatus Status { get; set; } = LeadStatus.New;
    public string Comment { get; set; } = string.Empty;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}

public enum LeadStatus
{
    New,
    InProgress,
    Completed,
    Cancelled
}