using Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IAdminService
    {
        Task<IEnumerable<UserResponse>> GetAllUsersAsync();
        Task<IEnumerable<TransactionResponseDto>> GetUserTransactionByAdminAsync(Guid userid, DateTime? month = null);
        Task<bool> DeactivateUserAsync (string userid);
        Task<bool> ReactivateUserAsync(string userid);

    }
}
