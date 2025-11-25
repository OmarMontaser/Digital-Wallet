using Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Services
{
    public class MockPaymentProvider : IPaymentProvider
    {
        public  Task<(bool, string)> processPaymentAsync(decimal amount, string provider)
        {
            // For now always succeed
            var reference = $"{provider}_{Guid.NewGuid()}";
            return Task.FromResult((true,reference)) ;
        }

        public Task<(bool success, string ProviderReference)> ProcessWithdrawAsync(decimal amount, string provider)
        {
            var reference = $"{provider}_WD_{Guid.NewGuid()}";
            return Task.FromResult((true, reference));
        }
    }
}
