using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Data;
using k8s.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using static Application.DTOs.WalletDto;

namespace Tests
{
    public class WalletServiceTests
    {
        private readonly Mock<IPaymentProvider> _paymentMock;
        private readonly Mock<IDistributedCache> _cacheMock;
        private readonly Mock<ILogger<WalletService>> _loggerMock;
        private readonly Mock<IHttpContextAccessor> _httpContextMock;
        private readonly Mock<ISmsNotificationService> _smsMock;
        private readonly ApplicationDbContext _context;
        private readonly WalletService _service;

        public WalletServiceTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _paymentMock = new Mock<IPaymentProvider>();
            _cacheMock = new Mock<IDistributedCache>();
            _loggerMock = new Mock<ILogger<WalletService>>();
            _httpContextMock = new Mock<IHttpContextAccessor>();
            _smsMock = new Mock<ISmsNotificationService>();

            _service = new WalletService(
                _paymentMock.Object,
                _context,
                _cacheMock.Object,
                _loggerMock.Object,
                _httpContextMock.Object,
                _smsMock.Object
            );
        }

        [Fact]
        public async Task AddMoneyAsync_Should_Create_Wallet_And_Add_Money()
        {
            // Arrange
            var userId = Guid.NewGuid();

            var request = new AddMoneyRequst
            (
                userId.ToString(),
                100m,
                "MockPay"
            );

            _paymentMock
                .Setup(p => p.processPaymentAsync(100, "MockPay"))
                .ReturnsAsync((true, "REF123"));


            // Act
            var result = await _service.AddMoneyAsync(request);

            // Assert
            var wallet = await _context.Wallets.FirstAsync(w => w.UserId == userId.ToString());

            wallet.Balance.Should().Be(100);

            var tx = await _context.WalletTransactions.FirstAsync();
            tx.Amount.Should().Be(100);
            tx.Type.Should().Be(TransactionType.Credit);
            tx.ProviderReferance.Should().Be("REF123");

            result.NewBalance.Should().Be(100);
            result.providerReference.Should().Be("REF123");
        }


        [Fact]
        public async Task AddMoneyAsync_Should_Throw_When_Payment_Fails()
        {
            // Arrange
            var request = new AddMoneyRequst
            (
                "u1",
                50m,
                "MockPay"
            );

            _paymentMock
                .Setup(p => p.processPaymentAsync(50, "MockPay"))
                .ReturnsAsync((false, null));

            // Act
            Func<Task> act = async () => await _service.AddMoneyAsync(request);

            // Assert
            await act.Should()
                .ThrowAsync<InvalidOperationException>()
                .WithMessage("Payment Failed");
        }


        [Fact]
        public async Task TransferAsync_Should_Throw_When_Sender_Has_Insufficient_Balance()
        {
            // Arrange
            var senderId = "user1";
            var receiverId = "user2";

            _context.Wallets.Add(new Wallet { UserId = senderId, Balance = 50 });
            _context.Wallets.Add(new Wallet { UserId = receiverId, Balance = 0 });
            await _context.SaveChangesAsync();

            var request = new TransferRequest
            (
                senderId.ToString(),
                receiverId.ToString(),
                100m,
                "Test Passed"
            );

            // Act
            Func<Task> act = async () => await _service.TransferAsync(request);

            // Assert
            await act.Should()
                .ThrowAsync<InvalidOperationException>()
                .WithMessage("Insufficient Balance");
        }

        [Fact]
        public async Task TransferAsync_Should_Throw_When_Sender_Transfers_To_Self()
        {
            // Arrange
            var userId1 = "user1";
            var userId2 = "user2";

            _context.Wallets.Add(new Wallet { UserId = userId1, Balance = 200 });
            await _context.SaveChangesAsync();

            var request = new TransferRequest
            (
                userId1.ToString(),
                userId2.ToString(),
                50m,
                "Test Passed"
            );

            // Act
            Func<Task> act = async () => await _service.TransferAsync(request);

            // Assert
            await act.Should()
                .ThrowAsync<InvalidOperationException>()
                .WithMessage("Can Not Transfer To Same Wallet");
        }


        [Fact]
        public async Task TransferAsync_Should_Transfer_Money_And_Create_Transactions()
        {
            // Arrange
            var senderId = Guid.NewGuid();
            var receiverId = Guid.NewGuid();

            var senderWallet = new Wallet { UserId = senderId.ToString(), Balance = 200m };
            var receiverWallet = new Wallet { UserId = receiverId.ToString(), Balance = 50m };

            _context.Wallets.Add(senderWallet);
            _context.Wallets.Add(receiverWallet);
            await _context.SaveChangesAsync();

            // Create request using your record constructor
            var request = new TransferRequest(
                senderId.ToString(),
                receiverId.ToString(),
                100m,
                "Test transfer"
            );

            // Act
            var result = await _service.TransferAsync(request);

            // Assert response values
            result.SenderNewBalance.Should().Be(100m);
            result.ReceiverNewBalance.Should().Be(150m);
            result.TransactionRef.Should().NotBeNullOrEmpty();

            // Assert DB state
            var transactions = await _context.WalletTransactions.ToListAsync();
            transactions.Should().HaveCount(2);

            var senderTx = transactions.Single(x => x.WalletId == senderWallet.Id);
            var receiverTx = transactions.Single(x => x.WalletId == receiverWallet.Id);

            senderTx.Type.Should().Be(TransactionType.Debit);
            senderTx.Amount.Should().Be(100m);

            receiverTx.Type.Should().Be(TransactionType.Credit);
            receiverTx.Amount.Should().Be(100m);
        }





        [Fact]
        public async Task TransferAsync_Should_Rollback_When_Exception_Occurs()
        {
            // Arrange
            var senderId = Guid.NewGuid();
            var receiverId = Guid.NewGuid();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var fakeContext = new Mock<ApplicationDbContext>(options);
            fakeContext.Setup(c => c.Wallets).CallBase();
            fakeContext.Setup(c => c.WalletTransactions).CallBase();

            fakeContext.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
                       .ThrowsAsync(new Exception("DB Error"));

            fakeContext.Object.Wallets.Add(new Wallet { UserId = senderId.ToString(), Balance = 300 });
            fakeContext.Object.Wallets.Add(new Wallet { UserId = receiverId.ToString(), Balance = 50 });
            await fakeContext.Object.SaveChangesAsync();

            var service = new WalletService(
                _paymentMock.Object,
                fakeContext.Object,
                _cacheMock.Object,
                _loggerMock.Object,
                _httpContextMock.Object,
                _smsMock.Object
            );

            var request = new TransferRequest(
                 senderId.ToString(),
                 receiverId.ToString(),
                 100m,
                 "Test transfer"
            );

            // Act
            Func<Task> act = async () => await service.TransferAsync(request);

            // Assert
            await act.Should().ThrowAsync<Exception>().WithMessage("DB Error");

            var senderWallet = fakeContext.Object.Wallets.First(w => w.UserId == senderId.ToString());
            var receiverWallet = fakeContext.Object.Wallets.First(w => w.UserId == receiverId.ToString());

            senderWallet.Balance.Should().Be(300);
            receiverWallet.Balance.Should().Be(50);
        }



        [Fact]
        public async Task GetBalanceAsync_Should_Return_From_Cache_When_Available()
        {
            // Arrange
            var userId = "user-123";

            var httpContext = new DefaultHttpContext();
            httpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(new Claim[] { new Claim("uid", userId) })
            );

            _httpContextMock.Setup(x => x.HttpContext).Returns(httpContext);

            _cacheMock.Setup(c => c.GetStringAsync($"wallet:{userId}", default))
                      .ReturnsAsync("250.50");

            var service = new WalletService(
                null, _context, _cacheMock.Object,
                _loggerMock.Object, _httpContextMock.Object, null);

            // Act
            var result = await service.GetBalanceAsync();

            // Assert
            result.UserId.Should().Be(userId);
            result.balance.Should().Be(250.50m);
            result.FromCache.Should().BeTrue();

            _cacheMock.Verify(c => c.GetStringAsync($"wallet:{userId}", default), Times.Once);
        }


        [Fact]
        public async Task GetBalanceAsync_Should_Fetch_From_DB_When_Cache_Missed()
        {
            // Arrange
            var userId = "user-123";

            var httpContext = new DefaultHttpContext();
            httpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(new[] { new Claim("uid", userId) })
            );
            _httpContextMock.Setup(x => x.HttpContext).Returns(httpContext);

            _cacheMock.Setup(c => c.GetStringAsync($"wallet:{userId}", default))
                      .ReturnsAsync((string)null);

            _context.Wallets.Add(new Wallet { UserId = userId, Balance = 999m });
            await _context.SaveChangesAsync();

            var service = new WalletService(
                null, _context, _cacheMock.Object,
                _loggerMock.Object, _httpContextMock.Object, null);

            // Act
            var result = await service.GetBalanceAsync();

            // Assert
            result.balance.Should().Be(999m);
            result.FromCache.Should().BeFalse();

            // Cache should be updated
            _cacheMock.Verify(c => c.SetStringAsync(
                $"wallet:{userId}",
                "999",
                It.IsAny<DistributedCacheEntryOptions>(),
                default), Times.Once);
        }


        [Fact]
        public async Task GetBalanceAsync_Should_Throw_When_UserId_Missing()
        {
            // Arrange
            _httpContextMock.Setup(x => x.HttpContext)
                                    .Returns(new DefaultHttpContext()); // no claims

            var service = new WalletService(
                null, _context, _cacheMock.Object,
                _loggerMock.Object, _httpContextMock.Object, null);

            // Act
            Func<Task> act = async () => await service.GetBalanceAsync();

            // Assert
            await act.Should().ThrowAsync<UnauthorizedAccessException>()
                .WithMessage("User ID not found in token.");
        }


        [Fact]
        public async Task GetBalanceAsync_Should_Throw_When_Wallet_Not_Found()
        {
            // Arrange
            var userId = "user-123";

            var httpContext = new DefaultHttpContext();
            httpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(new Claim[] { new Claim("uid", userId) })
            );
            _httpContextMock.Setup(x => x.HttpContext).Returns(httpContext);

            _cacheMock.Setup(c => c.GetStringAsync($"wallet:{userId}", default))
                      .ReturnsAsync((string)null);

            var service = new WalletService(
                null, _context, _cacheMock.Object,
                _loggerMock.Object, _httpContextMock.Object, null);

            // Act
            Func<Task> act = async () => await service.GetBalanceAsync();

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("Wallet not Found");
        }




    }
}
