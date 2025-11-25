using Application.DTOs;
using Application.Helper;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using static Application.DTOs.WalletDto;

namespace Application.Services
{
    public class WalletService : IWalletService
    {
        private readonly IPaymentProvider _paymentProvider;
        private readonly ApplicationDbContext _context;
        private readonly IDistributedCache _cache;
        private readonly ILogger<WalletService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ISmsNotificationService _sms;
        public WalletService(
            IPaymentProvider paymentProvider,
            ApplicationDbContext context,
            IDistributedCache cache,
            ILogger<WalletService> logger,
            IHttpContextAccessor httpContextAccessor,
            ISmsNotificationService sms
            )
        
        {
            _paymentProvider = paymentProvider;
            _context = context;
            _cache = cache;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _sms = sms;
        }

        public async Task<AddMoneyResponse> AddMoneyAsync(AddMoneyRequst request)
        {
            _logger.LogInformation("Addedmoney Started for UserId={UserId}, Amount={Amount}", request.UserId, request.Amount);

            var wallet = await _context.Wallets.Include(w => w.Transactions).FirstOrDefaultAsync(w => w.UserId == request.UserId);
            
            if(wallet == null)
            {
                wallet = new Wallet { UserId= request.UserId , Balance=0};
                await _context.Wallets.AddAsync(wallet);
            }

            await CheckTransactionLimitsAsync(wallet.Id, request.Amount);


            var (success, provideRef) = await _paymentProvider.processPaymentAsync(request.Amount, request.provider);

            if(!success)
            {
                _logger.LogWarning("Payment failed for UserId={UserId}, Amount={Amount}", request.UserId, request.Amount);
                throw new InvalidOperationException("Payment Failed");
            }

            wallet.Balance += request.Amount;
            var transaction = new WalletTransaction
            {
                Wallet = wallet,
                Amount = request.Amount,
                TransactionDate = DateTime.UtcNow,
                Type = TransactionType.Credit,
                ProviderReferance = provideRef
            };

            await _context.WalletTransactions.AddAsync(transaction);
            await _context.SaveChangesAsync();

            /*
            await _sms.SendAsync(wallet.User.PhoneNumber, $"Amount {request.Amount} added successfully");
            */
            
            _logger.LogInformation("Addedmoney Completed for UserId={UserId}, New Balance={Balance}, TransactionId ={ TransactionId}", 
                request.UserId, wallet.Balance, transaction.Id);

            return new AddMoneyResponse(wallet.Balance, transaction.Id.ToString(), provideRef);

        }

        public async Task<TransferResponse> TransferAsync(TransferRequest request)
        {

            _logger.LogInformation("Transfer initiated : {Sender} -> {Reciver}, Amount={Amount}",
                request.SenderUserId, request.ReciverUserId, request.amount);
            
            if(request.amount <= 0)
            {
                throw new ArgumentException("Amount must be Positive");
            }

            if(request.SenderUserId == request.ReciverUserId)
            {
                throw new ArgumentException("Cannot transfer to same user");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            
            try
            {
                var senderWallet = await _context.Wallets
                    .Include(w => w.Transactions)
                    .FirstOrDefaultAsync(w => w.UserId == request.SenderUserId);

                var reciverWallet = await _context.Wallets
                    .Include(w => w.Transactions)
                    .FirstOrDefaultAsync(w => w.UserId == request.ReciverUserId);
                
                if (senderWallet == null || reciverWallet == null)
                    throw new InvalidOperationException("Both users must have wallets");

                if (senderWallet.Balance < request.amount)
                    throw new InvalidOperationException("Insufficient balance");


                await CheckTransactionLimitsAsync(senderWallet.Id, request.amount);


                senderWallet.Balance -= request.amount;
                reciverWallet.Balance += request.amount;


                var reference = $"TRF_{Guid.NewGuid()}";

                var senderTX = new WalletTransaction
                {
                    Wallet = senderWallet,
                    Amount = request.amount,
                    Type = TransactionType.Debit,
                    Description = request.Description ?? $"Transfer From {request.ReciverUserId}",
                    ProviderReferance = reference
                };



                var reciverTX = new WalletTransaction
                {
                    Wallet = reciverWallet,
                    Amount = request.amount,
                    Type = TransactionType.Credit,
                    Description = request.Description ?? $"Transfer From {request.SenderUserId}",
                    ProviderReferance = reference
                };

                await _context.WalletTransactions.AddRangeAsync(senderTX, reciverTX);
                await _context.SaveChangesAsync();

                /*
                await _sms.SendAsync(senderWallet.User.PhoneNumber,
            $"You sent {request.amount:C} to {reciverWallet.User.UserName}. Ref: {reference}");

                await _sms.SendAsync(reciverWallet.User.PhoneNumber,
                    $"You received {request.amount:C} from {senderWallet.User.UserName}. Ref: {reference}");
                */


                await transaction.CommitAsync();
                
                _logger.LogInformation("Transfer successful Ref={Ref}, Sender={Sender}, Receiver={Receiver}, Amount={Amount}",
        
                    reference, request.SenderUserId, request.ReciverUserId, request.amount);

                return new TransferResponse(senderWallet.Balance, reciverWallet.Balance, reference);

            }
            catch(Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Transfer failed Sender={Sender}, Receiver={Receiver}, Amount={Amount}",
                    request.SenderUserId, request.ReciverUserId, request.amount);
                throw;
            }

        }

        public async Task<WithdrawResponse> WithdrawAsync(WithdrawRequest request)
        {
            _logger.LogInformation("Withdraw initiated for UserId={UserID}, Amount={amount},Provider ={ Provider}",
                request.UserId, request.amount, request.Provider);

            if (request.amount <= 0)
                throw new ArgumentException("Amount must be greater than zero");


            using var dbTransaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var wallet = await _context.Wallets
                    .Include(w => w.Transactions)
                    .FirstOrDefaultAsync(w => w.UserId == request.UserId);

                if (wallet is null)
                    throw new InvalidOperationException("Wallet nout Found");

                await CheckTransactionLimitsAsync(wallet.Id, request.amount);


                if (wallet.Balance < request.amount)
                    throw new InvalidOperationException("Insufficient balance");


                wallet.Balance -= request.amount;

                var transaction = new WalletTransaction
                {
                    Wallet = wallet,
                    Amount = request.amount,
                    Type = TransactionType.Debit,
                    Description = $"Withdraw via {request.Provider}",
                    ProviderReferance = request.Provider
                };

                await _context.WalletTransactions.AddAsync(transaction);
                await _context.SaveChangesAsync();
                await dbTransaction.CommitAsync();

               /*
                   await _sms.SendAsync(wallet.User.PhoneNumber,
                   $"You added {request.amount:C} to your wallet successfully.");
               */


                _logger.LogInformation("Withdraw successful for UserId={UserId}, Amount={Amount}, NewBalance={Balance}",
                    request.UserId, request.amount, wallet.Balance);

                return new WithdrawResponse(wallet.Balance, transaction.Id.ToString(), request.Provider);
            }

            catch (Exception ex)
            {
                await dbTransaction.RollbackAsync();
                _logger.LogError(ex, "Withdraw failed for UserId={UserId}, Amount={Amount}", request.UserId, request.amount);
                throw;

            }

        }
        public async Task<WalletBalanceResponse> GetBalanceAsync()
        {

            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;
            
            if (string.IsNullOrEmpty(userId))
                  throw new UnauthorizedAccessException("User ID not found in token.");
            
            _logger.LogInformation("GetBalance strated from UserId={UserId}", userId);


            var cacheKey = $"wallet:{userId}";
            string? chachedBalance = await _cache.GetStringAsync(cacheKey);

            if(!string.IsNullOrEmpty(chachedBalance) && decimal.TryParse(chachedBalance, out var balanceFromCache))
            {
                _logger.LogInformation("Balance retrived from cach for UserId={UserId}", userId);
                return new WalletBalanceResponse(userId, balanceFromCache,DateTime.UtcNow,FromCache:true);
            }

            _logger.LogInformation("cache miss from UserId={UserId}. Fetching from database...", userId);

            var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == userId);
            if(wallet is null)
            {
                _logger.LogWarning("Wallet not Found for UserId={UserId}", userId);
                throw new InvalidOperationException("Wallet not Found");
            }

            // Update Redis Cache
            await _cache.SetStringAsync(cacheKey,
                wallet.Balance.ToString(),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });
            
            _logger.LogInformation("Balance cached and retruned from User={UserId}, Balance={Balance}", userId, wallet.Balance);

            return new WalletBalanceResponse(userId, wallet.Balance, DateTime.UtcNow, FromCache: false);

        }

        public async Task<IEnumerable<TransactionResponseDto>> GetUserTransactionHistoryAsync(TransactionFilterDto filter)
        {

            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;

            if (string.IsNullOrEmpty(userId))
                throw new UnauthorizedAccessException("User ID not found in token.");

            _logger.LogInformation("Fetching Transaction History fo UserId={UserId}", userId);

            var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == userId);
            if (wallet is null)
            {
                _logger.LogWarning("Wallet not Found for UserId={UserId}", userId);
                throw new InvalidOperationException("Wallet not Found");
            }

            var cachKey = filter.Monthly.HasValue
            ? $"transaction:{wallet.Id}:{filter.Monthly.Value:yyyy-MM}"
            : $"transaction:{wallet.Id}:all";


            var cachData = await _cache.GetStringAsync(cachKey);
            if (!string.IsNullOrEmpty(cachData)) 
            {
                _logger.LogInformation("Transaction history retrieved from cache for UserId={UserId}", userId);
                return JsonSerializer.Deserialize<List<TransactionResponseDto>>(cachData)!;
            }

            _logger.LogInformation("Cach miss for UserId={UserId}, Fetching from DB...", userId);

            var query = _context.WalletTransactions
                .Where(t => t.WalletId == wallet.Id);

            if (filter.Monthly.HasValue)
            {
                var startDate = new DateTime(filter.Monthly.Value.Year, filter.Monthly.Value.Month, 1);
                var endDate = startDate.AddMonths(1);
                query = query.Where(t=>t.TransactionDate >= startDate && t.TransactionDate < endDate);
            }

            var transactions = await query
                .OrderByDescending(t => t.TransactionDate)
                .Select(t => new TransactionResponseDto
                {
                    Id = t.Id,
                    Amount = t.Amount,
                    TransactionDate = t.TransactionDate,
                    Type = t.Type,

                }).ToListAsync();

            await _cache.SetStringAsync(
                cachKey,
                JsonSerializer.Serialize(transactions),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                });

            _logger.LogInformation("Cached Transaction History for UserId={UserId}", userId);

            return transactions;
        }




        private async Task CheckTransactionLimitsAsync(Guid walletId, decimal amount)
        {
            var today = DateTime.UtcNow.Date;
            var monthstart = new DateTime(today.Year, today.Month, 1);

            decimal dailyTotal = await _context.WalletTransactions
        .Where(t => t.Wallet.Id == walletId &&
                    t.CreatedAt >= today &&
                    t.CreatedAt < today.AddDays(1))
        .SumAsync(t => (decimal?)t.Amount) ?? 0m;

            decimal monthlyTotal = await _context.WalletTransactions
                .Where(t => t.Wallet.Id == walletId &&
                            t.CreatedAt >= monthstart)
                .SumAsync(t => (decimal?)t.Amount) ?? 0m;

            var newDailyTotal = dailyTotal + amount;
            var newMonthlyTotal = monthlyTotal + amount;

            if (newDailyTotal > TransactionLimits.DailyLimit)
            {
                _logger.LogWarning("Daily limit exceeded for WalletId={WalletId}. Attempted={Amount}, DailyTotal={Total}",
                    walletId, amount, newDailyTotal);
                throw new InvalidOperationException($"Daily transaction limit ({TransactionLimits.DailyLimit}) exceeded.");
            }
            if (newMonthlyTotal > TransactionLimits.MonthlyLimit)
            {
                _logger.LogWarning("Monthly limit exceeded for WalletId={WalletId}. Attempted={Amount}, MonthlyTotal={Total}",
                    walletId, amount, newMonthlyTotal);
                throw new InvalidOperationException($"Monthly transaction limit ({TransactionLimits.MonthlyLimit}) exceeded.");
            }

            _logger.LogInformation("Transaction within limits for WalletId={WalletId}", walletId);

        }

    }
}
