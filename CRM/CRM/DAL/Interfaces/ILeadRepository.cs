using CRM.Models;
using CRM.Shared.Lead;

namespace CRM.DAL.Interfaces;

public interface ILeadRepository : IRepository<Lead>
{
    Task<IEnumerable<Lead>> GetUserLeadsAsync(int userId);
    Task<IEnumerable<Lead>> GetAllWithUsersAsync();
    Task<(IEnumerable<Lead> items, int totalCount)> GetFilteredPagedAsync(LeadFilterRequest filter, int? userId);
}