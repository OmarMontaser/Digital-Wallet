using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Repositories.Implementation
{
    public class TransactionRepositoryAdmin : ITransactionRepositoryAdmin
    {
        private readonly ApplicationDbContext _context;

        public TransactionRepositoryAdmin(ApplicationDbContext context)
        {
                _context = context;
        }
        public async Task<IEnumerable<WalletTransaction>> GetUserTransactionByAdminAsync(Guid userid, DateTime? month = null)
        {
            var query = _context.WalletTransactions
                .Include(t => t.Wallet)
                .Where(t => t.Wallet.UserId == userid.ToString())
                .AsQueryable();


            if (month.HasValue)
            {
                var start = new DateTime(month.Value.Year, month.Value.Month, 1);
                var end = start.AddMonths(1);
                query = query.Where(t=>t.CreatedAt>=start && t.CreatedAt < end);
            }

            return await query.OrderByDescending(t => t.CreatedAt)
                .AsNoTracking()
                .ToListAsync();
        }
    }
}
