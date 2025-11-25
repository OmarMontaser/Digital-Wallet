using Application.DTOs;
using Application.Interfaces;
using Application.Services;
using Castle.Core.Configuration;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Tests
{
    public class AuthServiceTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly AuthService _authservice;
        private readonly JWT _jwtOptions;
        public AuthServiceTests()
        {
            _userManagerMock = MockUserManager();

            _jwtOptions = new JWT
            {
                Key = "VeryStrongSecretKeyForUnitTesting123!",
                Issuer = "TestIssuer",
                Audience = "TestAudience",
                ExpireMinutes = 60
            };

            var jwtMock = new Mock<IOptions<JWT>>();
            jwtMock.Setup(x => x.Value).Returns(_jwtOptions);

            _authservice = new AuthService(_userManagerMock.Object, jwtMock.Object);
        }

        [Fact]
        public async Task Register_should_create_user_and_return_jwt()
        {
            //Arrange
            var dto = new RegisterDto
            {
                FirsName = "John",
                LastName = "Doe",
                Username = "johndoe",
                Email = "john@example.com",
                Password = "Test@123"
            };

            _userManagerMock.Setup(x => x.FindByEmailAsync(dto.Email))
                    .ReturnsAsync((ApplicationUser)null);

            _userManagerMock.Setup(x => x.FindByNameAsync(dto.Username))
                .ReturnsAsync((ApplicationUser)null);

            _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), dto.Password))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock.Setup(x => x.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock.Setup(x => x.GetClaimsAsync(It.IsAny<ApplicationUser>()))
                .ReturnsAsync(new List<Claim>());

            _userManagerMock.Setup(x => x.GetRolesAsync(It.IsAny<ApplicationUser>()))
                .ReturnsAsync(new List<string> { "User" });

            // Act

            var result = await _authservice.RegisterAsync(dto);

            // Assert 
            result.Should().NotBeNull();
            result.IsAuthenticated.Should().BeTrue();
            result.Token.Should().NotBeNullOrEmpty();
            result.Roles.Should().Contain("User");
            result.Email.Should().Be(dto.Email);
        }

        [Fact]
        public async Task Register_should_return_error_when_email_exists()
        {
            var dto = new RegisterDto
            {
                FirsName = "John",
                LastName = "Doe",
                Username = "johndoe",
                Email = "existing@example.com",
                Password = "Test@123"
            };

            _userManagerMock.Setup(x => x.FindByEmailAsync(dto.Email))
                .ReturnsAsync(new ApplicationUser());

            var result = await _authservice.RegisterAsync(dto);
            result.message.Should().Be("Email is already registered!");
            result.IsAuthenticated.Should().BeFalse();
        }


        [Fact]
        public async Task GetTokenAsync_Should_Return_JWT_For_Valid_Credentials()
        {
            // Arrange
            var dto = new LogInDto
            {
                Email = "user@example.com",
                Password = "Test@123"
            };

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                Email = dto.Email,
                UserName = "User1",
                IsActivate = true,
            };

            _userManagerMock.Setup(x => x.FindByEmailAsync(dto.Email))
               .ReturnsAsync(user);
            _userManagerMock.Setup(x => x.CheckPasswordAsync(user, dto.Password))
                .ReturnsAsync(true);
            _userManagerMock.Setup(x => x.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "User" });
            _userManagerMock.Setup(x => x.GetClaimsAsync(user))
                .ReturnsAsync(new List<Claim>());

            // Act 
            var result = await _authservice.GetTokenAsync(dto);

            // Assert 

            result.IsAuthenticated.Should().BeTrue();
            result.Token.Should().NotBeNullOrEmpty();
            result.Email.Should().Be(dto.Email);
            result.Roles.Should().Contain("User");

        }


        [Fact]
        public async Task GetTokenAsync_Should_Throw_When_User_Deactivated()
        {
            var dto = new LogInDto
            {
                Email = "inactive@example.com",
                Password = "Test@123"
            };

            var user = new ApplicationUser
            {
                Email = dto.Email,
                UserName = "user2",
                IsActivate = false
            };

            _userManagerMock.Setup(x => x.FindByEmailAsync(dto.Email))
                .ReturnsAsync(user);

            Func<Task> act = async () => await _authservice.GetTokenAsync(dto);

            await act.Should().ThrowAsync<UnauthorizedAccessException>()
                .WithMessage("Account is deactivated");
        }

        [Fact]
        public async Task GetTokenAsync_Should_Return_Error_When_Invalid_Credentials()
        {
            var dto = new LogInDto
            {
                Email = "user@example.com",
                Password = "WrongPass"
            };

            var user = new ApplicationUser
            {
                Email = dto.Email,
                UserName = "user1",
                IsActivate = true
            };

            _userManagerMock.Setup(x => x.FindByEmailAsync(dto.Email))
                .ReturnsAsync(user);
            _userManagerMock.Setup(x => x.CheckPasswordAsync(user, dto.Password))
                .ReturnsAsync(false);

            var result = await _authservice.GetTokenAsync(dto);

            result.IsAuthenticated.Should().BeFalse();
            result.message.Should().Be("Email or password is incorrect!");
        }

        // --- Helpers ---
        private static Mock<UserManager<ApplicationUser>> MockUserManager()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();
            return new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null);
        }
    }
}