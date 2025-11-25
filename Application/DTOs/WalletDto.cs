using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.DTOs
{
    public class WalletDto
    {
        public record AddMoneyRequst(string UserId, decimal Amount, string provider);
        public record AddMoneyResponse(decimal NewBalance, string transactionId, string providerReference);
        public record TransferRequest(string SenderUserId, string ReciverUserId, decimal amount, string Description);
        public record TransferResponse(decimal SenderNewBalance, decimal ReceiverNewBalance, string TransactionRef);
        public record WithdrawRequest(string UserId, decimal amount, string Provider);
        public record WithdrawResponse(decimal NewBalance, string TransactionId, string Provider);
        public record WalletBalanceResponse(string UserId, decimal balance, DateTime RetrivedAr, bool FromCache);


    }
}
