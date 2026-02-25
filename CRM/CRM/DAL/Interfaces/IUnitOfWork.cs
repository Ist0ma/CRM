namespace CRM.DAL.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    ILeadRepository Leads { get; }

    Task<int> SaveChangesAsync();
}