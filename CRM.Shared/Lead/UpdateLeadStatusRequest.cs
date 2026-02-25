namespace CRM.Shared.Lead;
public class UpdateLeadStatusRequest
{
    public int Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
}