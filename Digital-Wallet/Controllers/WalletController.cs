using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static Application.DTOs.WalletDto;

namespace Digital_Wallet.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WalletController : ControllerBase
    {
        private readonly IWalletService _walletService;
        public WalletController(IWalletService walletService)
        {
            _walletService = walletService;
        }

        [HttpPost("add-money")]
        //[Authorize("User")]
        public async Task<IActionResult> AddMoney([FromBody] AddMoneyRequst req)
        {
            var response = await _walletService.AddMoneyAsync(req);
            return Ok(response);
        }

        [HttpPost("transfer")]
        //[Authorize]

        public async Task<IActionResult> Transfer([FromBody] TransferRequest request)
        {
            var result = await _walletService.TransferAsync(request);
            return Ok(result);
        }


        [HttpPost("withdraw")]
        //[Authorize]
        public async Task<IActionResult> Withdraw([FromBody] WithdrawRequest request)
        {
            var result = await _walletService.WithdrawAsync(request);
            return Ok(result);
        }
        
        [HttpGet("balance")]
        //[Authorize]
        public async Task<IActionResult> GetBalance()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User Id not Found in token");

            var result = await _walletService.GetBalanceAsync();
            return Ok(result);
        }


        [HttpGet("transactionHistory")]
        //[Authorize]
        public async Task<IActionResult> GetTransactionHistory([FromQuery] TransactionFilterDto filter)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User Id not Found in token");

            var transaction = await _walletService.GetUserTransactionHistoryAsync(filter);
            return Ok(transaction);
        }
    }
}
