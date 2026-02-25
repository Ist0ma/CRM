using CRM.DAL.Interfaces;
using CRM.DAL.Repositories;
using CRM.Data;

namespace CRM.DAL;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private IUserRepository? _userRepository;
    private ILeadRepository? _leadRepository;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users
    {
        get
        {
            _userRepository ??= new UserRepository(_context);
            return _userRepository;
        }
    }
    public ILeadRepository Leads
    {
        get
        {
            _leadRepository ??= new LeadRepository(_context);
            return _leadRepository;
        }
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
