using Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class WalletTransaction
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid WalletId { get; set; }
        public decimal Amount { get; set; }
        public TransactionType Type { get; set; } // Creadit or Debit or Transfer
        public string? Status {  get; set; } // Sucess,Failed,Pending
        public string Description { get; set; } = string.Empty;
        public string ProviderReferance { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
        public DateTime CreatedAt {  get; set; } = DateTime.UtcNow;
      
        public Wallet Wallet { get; set; }
    }
}
