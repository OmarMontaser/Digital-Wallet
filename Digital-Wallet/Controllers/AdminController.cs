using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digital_Wallet.Controllers
{
    //[Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;
        private readonly ILogger<AdminController> _logger;


        public AdminController(IAdminService adminService,
            ILogger<AdminController> logger)
        {
            _adminService = adminService;
            _logger = logger;
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers()
        {
            _logger.LogInformation("Admin requested user list");
            var users = await _adminService.GetAllUsersAsync();
            return Ok(users);
        }

        [HttpGet("users/transactions")]
        public async Task<IActionResult> GetUserTransactions(Guid userid, [FromQuery] DateTime? month)
        {
            _logger.LogInformation("Admin requested transactions for UserId={UserId}, Month={Month}", userid, month);
            var transactions = await _adminService.GetUserTransactionByAdminAsync(userid, month);
            return Ok(transactions);
        }

        [HttpPut("deactivate/{userid}")]
        public async Task<IActionResult> DeactivateUser(string userid)
        {
            _logger.LogInformation($"Admin requested user deactivation for userId {userid}", userid);
            var result = await _adminService.DeactivateUserAsync(userid);
            if (!result)
                return BadRequest("User already deactivated");
            return Ok(new { message = "User deactivated successfully" });
        }

        [HttpPost("reactivate/{userId}")]
        public async Task<IActionResult> ReactivateUser(string userId)
        {
            await _adminService.ReactivateUserAsync(userId);
            return Ok(new { Message = "User reactivated successfully" });
        }

    }
}
