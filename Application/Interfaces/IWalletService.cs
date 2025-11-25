using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using  Application.DTOs;
using static Application.DTOs.WalletDto;

namespace Application.Interfaces
{
    public interface IWalletService
    {
        Task <AddMoneyResponse> AddMoneyAsync(AddMoneyRequst request);
        Task <TransferResponse> TransferAsync(TransferRequest request);
        Task<WithdrawResponse> WithdrawAsync(WithdrawRequest request);
        Task<WalletBalanceResponse> GetBalanceAsync();
        Task<IEnumerable<TransactionResponseDto>> GetUserTransactionHistoryAsync(TransactionFilterDto filter);
    }
}
