using CRM.DAL.Interfaces;
using CRM.Data;
using CRM.Models;
using CRM.Shared.Lead;
using Microsoft.EntityFrameworkCore;

namespace CRM.DAL.Repositories;

public class LeadRepository : Repository<Lead>, ILeadRepository
{
    public LeadRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Lead>> GetUserLeadsAsync(int userId)
    {
        return await _dbSet.Where(l => l.UserId == userId).ToListAsync();
    }
    public async Task<IEnumerable<Lead>> GetAllWithUsersAsync()
    {
        return await _dbSet.Include(l => l.User).ToListAsync();
    }
    public async Task<(IEnumerable<Lead> items, int totalCount)> GetFilteredPagedAsync(LeadFilterRequest filter, int? userId)
    {
        var query = _dbSet.Include(l => l.User).AsQueryable();

        if (filter.OnlyMyLeads && userId.HasValue)
        {
            query = query.Where(l => l.UserId == userId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var searchLower = filter.SearchTerm.ToLower();
            query = query.Where(l =>
                l.Name.ToLower().Contains(searchLower) ||
                l.Phone.Contains(searchLower) ||
                l.Email.ToLower().Contains(searchLower));
        }

        var totalCount = await query.CountAsync();

        query = filter.SortBy switch
        {
            "Name" => filter.SortDescending ? query.OrderByDescending(l => l.Name) : query.OrderBy(l => l.Name),
            "Phone" => filter.SortDescending ? query.OrderByDescending(l => l.Phone) : query.OrderBy(l => l.Phone),
            "Email" => filter.SortDescending ? query.OrderByDescending(l => l.Email) : query.OrderBy(l => l.Email),
            "Status" => filter.SortDescending ? query.OrderByDescending(l => l.Status) : query.OrderBy(l => l.Status),
            "CreatedBy" => filter.SortDescending ? query.OrderByDescending(l => l.User.Username) : query.OrderBy(l => l.User.Username),
            _ => filter.SortDescending ? query.OrderByDescending(l => l.Id) : query.OrderBy(l => l.Id)
        };

        var items = await query
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return (items, totalCount);
    }
}
