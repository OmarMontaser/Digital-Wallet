using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Repositories.Implementation;
using Infrastructure.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Application.Services
{
    public class AdminService : IAdminService
    {
        private readonly IUserRepository _userRepository;
        private readonly IDistributedCache _cache;
        private readonly ILogger<AdminService> _logger;
        private readonly ITransactionRepositoryAdmin _transactionRepositoryAdmin;
        private readonly UserManager<ApplicationUser> _userManager;


        private static readonly JsonSerializerOptions _jsonOptions =
       new JsonSerializerOptions
       {
           PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
           Converters = { new JsonStringEnumConverter() }
       };

        public AdminService(IUserRepository userRepository,
            IDistributedCache cache,
            ILogger<AdminService> logger,
            ITransactionRepositoryAdmin transactionRepositoryAdmin,
            UserManager<ApplicationUser> userManager
            )
        {
            _userRepository = userRepository;
            _cache = cache;
            _logger = logger;
            _transactionRepositoryAdmin = transactionRepositoryAdmin;
            _userManager = userManager;
        }

        public async Task<IEnumerable<UserResponse>> GetAllUsersAsync()
        {
            string cacheKey = "AllUserCache";

            _logger.LogInformation("Fetching all User with Redis Cache");

            var cachedData = await _cache.GetStringAsync(cacheKey);
            if (cachedData is not null)
            {
                _logger.LogInformation("user fetched from cache");
                return JsonSerializer.Deserialize<IEnumerable<UserResponse>>(cachedData, _jsonOptions)!;
            }

            _logger.LogInformation("Cache miss: fetching users from DB");
            var users = await _userRepository.GetAllUsersAsync();

            var response = users.Select(u => new UserResponse
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.Email,
            }).ToList();

            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            };
            await _cache.SetStringAsync(
            cacheKey,
            JsonSerializer.Serialize(response, _jsonOptions),
            cacheOptions);
            return response;
        }

        public async Task<IEnumerable<TransactionResponseDto>> GetUserTransactionByAdminAsync(Guid userId, DateTime? month = null)
        {
            string cacheKey = month.HasValue
              ? $"User:{userId}:Transaction:{month.Value:yyyyMM}"
              : $"User:{userId}:Transaction:All";


            var cachedData = await _cache.GetStringAsync(cacheKey);
            if (cachedData is not null)
            {
                _logger.LogInformation("Fetched transaction for user={userId} from redis cache", userId);
                return JsonSerializer.Deserialize<IEnumerable<TransactionResponseDto>>(cachedData, _jsonOptions)!;
            }


            _logger.LogInformation("Cache miss for User={UserId}, fetching transactions from DB", userId);

            var transactions = await _transactionRepositoryAdmin.GetUserTransactionByAdminAsync(userId, month);

            var response = transactions.Select(t => new TransactionResponseDto
            {
                Id = t.Id,
                Amount = t.Amount,
                Type = t.Type,
                TransactionDate = t.TransactionDate,
            }).ToList();

            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            };
            await _cache.SetStringAsync(
                cacheKey,
                JsonSerializer.Serialize(response, _jsonOptions),
                cacheOptions);

            return response;

        }


        public async Task<bool> DeactivateUserAsync(string userid)
        {
            _logger.LogInformation("Admin attempting to deactivate UserId={userid}", userid);
           
            var user = await _userManager.FindByIdAsync(userid);
            if (user == null)
            {
                _logger.LogWarning("User not found for deactivation: UserId={userid}", userid);
                throw new KeyNotFoundException("User not found");
            }

            if (!user.IsActivate)
            {
                _logger.LogWarning("User already deactivated: UserId={userid}", userid);
                return false;
            }

            user.IsActivate = false;
 
            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                _logger.LogError("Failed to deactivate user: UserId={userid}, Errors={Errors}",
                    userid, string.Join(", ", result.Errors.Select(e => e.Description)));
                throw new InvalidOperationException("Failed to deactivate user");
            }
            return true;

        }

        public async Task<bool> ReactivateUserAsync(string userid)
        {
            _logger.LogInformation("Admin attempting to Reactivate UserId={userid}", userid);

            var user = await _userManager.FindByIdAsync(userid);
            if (user == null)
            {
                _logger.LogWarning("User not found for Reactivation: UserId={userid}", userid);
                throw new KeyNotFoundException("User not found");
            }

            if (user.IsActivate)
            {
                _logger.LogWarning("User already Reactivated: UserId={userId}", userid);
                return true;
            }

            user.IsActivate = true;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                _logger.LogError("Failed to Reactivate user: UserId={UserId}, Errors={Errors}",
                    userid, string.Join(", ", result.Errors.Select(e => e.Description)));
                throw new InvalidOperationException("Failed to Reactivate user");
            }
            return true;

        }


    }
}
