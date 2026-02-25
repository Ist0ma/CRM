namespace CRM.Shared.Lead;
public class LeadFilterRequest
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SearchTerm { get; set; }
    public string SortBy { get; set; } = "Id";
    public bool SortDescending { get; set; } = true;
    public bool OnlyMyLeads { get; set; } = false;
}