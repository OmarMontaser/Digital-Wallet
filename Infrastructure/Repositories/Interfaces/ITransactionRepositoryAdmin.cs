using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Repositories.Interfaces
{
    public interface ITransactionRepositoryAdmin
    {
        Task<IEnumerable<WalletTransaction>> GetUserTransactionByAdminAsync(Guid userid, DateTime? month = null);
    }
}
