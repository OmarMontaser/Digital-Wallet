using Application.DTOs;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure;
using Infrastructure.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Xunit;
namespace Tests
{
    public class AdminServiceTests
    {
        private readonly Mock<IUserRepository> _userRepoMock;
        private readonly Mock<ITransactionRepositoryAdmin> _transactionRepoMock;
        private readonly Mock<IDistributedCache> _cacheMock;
        private readonly Mock<ILogger<AdminService>> _loggerMock;
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly AdminService _service;


        public AdminServiceTests()
        {
            _userRepoMock = new Mock<IUserRepository>();
            _transactionRepoMock = new Mock<ITransactionRepositoryAdmin>();
            _cacheMock = new Mock<IDistributedCache>();
            _loggerMock = new Mock<ILogger<AdminService>>();
            _userManagerMock = MockUserManager();

            _service = new AdminService(

                _userRepoMock.Object,
                _cacheMock.Object,
                _loggerMock.Object,
                _transactionRepoMock.Object,
                _userManagerMock.Object
                );
        }

        private static readonly JsonSerializerOptions _jsonOptions =
                 new JsonSerializerOptions
                 {
                     PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                     Converters = { new JsonStringEnumConverter() }
                 };


        [Fact]
        public async Task GetAllUserAsync_should_return_from_cache_when_available()
        {

            // Arrange
            var cachedUsers = new List<UserResponse>
                {
                    new UserResponse {Id = Guid.NewGuid().ToString(), Email = "a@a.com", UserName = "Aly" }
                };
            var json = JsonSerializer.Serialize(cachedUsers , _jsonOptions);
            _cacheMock.Setup(c => c.GetStringAsync("AllUserCache", default))
                .ReturnsAsync(json);

            // Act
            var result = await _service.GetAllUsersAsync();

            // Assert
            result.Should().HaveCount(1);
            
            _userRepoMock.Verify(x => x.GetAllUsersAsync(), Times.Never);
            
            _cacheMock.Verify(c =>
                c.GetStringAsync("AllUserCache", default), Times.Once);

        }

        [Fact]
        public async Task GetAllUsersAsync_Should_Fetch_From_DB_When_Cache_Missed()
        {
            _cacheMock.Setup(c => c.GetStringAsync("AllUserCache", default))
                .ReturnsAsync((string)null);

            var dbusers = new List<ApplicationUser>
            {
                new ApplicationUser {Id = Guid.NewGuid().ToString(), UserName="john", Email= "joo@example.com"}
            };

            _userRepoMock.Setup(r =>r.GetAllUsersAsync())
                .ReturnsAsync(dbusers);

            var result = await _service.GetAllUsersAsync();

            result.Should().HaveCount(1);
            result.First().Email.Should().Be("joo@example.com");
                       
            _userRepoMock.Verify(x=>x.GetAllUsersAsync(), Times.Once);

            _cacheMock.Verify(c =>
                   c.SetStringAsync(
                  "AllUserCache",
                  It.IsAny<string>(),
                  It.IsAny<DistributedCacheEntryOptions>(),
                  default),
                  Times.Once);
        }

        [Fact]
        public async Task GetUserTransactionByAdminAsync_Should_Return_From_Cache_When_Available()
        {
            var userId = Guid.NewGuid();
            var cacheKey = $"User:{userId}:Transaction:All";

            var expectedTransactions = new List<TransactionResponseDto>
            {
                      new TransactionResponseDto {
                      Id = Guid.NewGuid(),
                      Amount = 500,
                      Type = TransactionType.Transfer,
                      TransactionDate = DateTime.UtcNow
                      }
            };

            var cachedJson = JsonSerializer.Serialize(expectedTransactions, _jsonOptions);


            _cacheMock.Setup(c => c.GetStringAsync(cacheKey, default))
                .ReturnsAsync(cachedJson);

            var result = await _service.GetUserTransactionByAdminAsync(userId);

            result.Should().HaveCount(1);
          
            result.First().Type.Should().Be(TransactionType.Transfer);

            _transactionRepoMock.Verify(r => r.GetUserTransactionByAdminAsync(It.IsAny<Guid>(), It.IsAny<DateTime?>()), Times.Never);
        }

        [Fact]
        public async Task GetUserTransactionByAdminAsync_Should_Fetch_From_DB_When_Cache_Missed()
        {
            // Arrange
            var userId = Guid.NewGuid();
            string cacheKey = $"User:{userId}:Transaction:All";

            _cacheMock.Setup(c =>
                c.GetStringAsync(cacheKey, default))
                .ReturnsAsync((string)null);

            var transactions = new List<WalletTransaction>
            {
              new WalletTransaction
                 {
                 Id = Guid.NewGuid(),
                 Amount = 200,
                 Type = TransactionType.Transfer,
                 TransactionDate = DateTime.UtcNow
                 }
            };

            _transactionRepoMock.Setup(r =>
                r.GetUserTransactionByAdminAsync(userId, null))
                .ReturnsAsync(transactions);

            // Act
            var result = await _service.GetUserTransactionByAdminAsync(userId);

            // Assert
            result.Should().HaveCount(1);
            result.First().Type.Should().Be(TransactionType.Transfer);

            _transactionRepoMock.Verify(r =>
                r.GetUserTransactionByAdminAsync(userId, null), Times.Once);

            _cacheMock.Verify(c =>
                c.SetStringAsync(
                    cacheKey,
                    It.IsAny<string>(),
                    It.IsAny<DistributedCacheEntryOptions>(),
                    default),
                Times.Once);
        }

        [Fact]
        public async Task DeactivateUserAsync_Should_Throw_When_User_Not_Found()
        {
            _userManagerMock.Setup(u => u.FindByIdAsync("1")).ReturnsAsync((ApplicationUser)null);

            Func<Task> act = async () => await _service.DeactivateUserAsync("1");

            await act.Should().ThrowAsync<KeyNotFoundException>()
                .WithMessage("User not found");
        }

        [Fact]
        public async Task DeactivateUserAsync_Should_Return_False_When_Already_Deactivated()
        {
            var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), IsActivate = false };
            _userManagerMock.Setup(u => u.FindByIdAsync("1")).ReturnsAsync(user);

            var result = await _service.DeactivateUserAsync("1");

            result.Should().BeFalse();
        }

        [Fact]
        public async Task DeactivateUserAsync_Should_Succeed_When_Valid()
        {
            var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), IsActivate = true };
            _userManagerMock.Setup(u => u.FindByIdAsync("1")).ReturnsAsync(user);
            _userManagerMock.Setup(u => u.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            var result = await _service.DeactivateUserAsync("1");

            result.Should().BeTrue();
        }

        [Fact]
        public async Task ReactivateUserAsync_Should_Succeed_When_Valid()
        {
            var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), IsActivate = false };
            _userManagerMock.Setup(u => u.FindByIdAsync("1")).ReturnsAsync(user);
            _userManagerMock.Setup(u => u.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            var result = await _service.ReactivateUserAsync("1");

            result.Should().BeTrue();
        }

        [Fact]
        public async Task ReactivateUserAsync_Should_Return_True_When_Already_Active()
        {
            var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), IsActivate = true };
            _userManagerMock.Setup(u => u.FindByIdAsync("1")).ReturnsAsync(user);

            var result = await _service.ReactivateUserAsync("1");

            result.Should().BeTrue();
        }


        private static Mock<UserManager<ApplicationUser>> MockUserManager()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();
            return new Mock<UserManager<ApplicationUser>>(store.Object, null, null, null, null, null, null, null, null);
        }


    }
}
