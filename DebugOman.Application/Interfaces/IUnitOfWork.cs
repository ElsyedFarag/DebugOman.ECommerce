using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Threading.Tasks;

namespace DebugOman.Application.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        // Generic Repository
        IRepository<T> Repository<T>() where T : class;

        // Save Changes
        Task<int> SaveChangesAsync();
        int SaveChanges();

        // =========================
        // Transactions
        // =========================
        Task<IDbContextTransaction> BeginTransactionAsync();
        Task CommitAsync();
        Task RollbackAsync();
    }
}