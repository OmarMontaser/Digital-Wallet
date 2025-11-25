using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IPaymentProvider
    {
        Task<(bool success, string ProviderReference)> processPaymentAsync(decimal amount, string provider);

        Task<(bool success, string ProviderReference)> ProcessWithdrawAsync(decimal amount, string provider);
    }
}
