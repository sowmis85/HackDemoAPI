namespace HackDemoAPI.Tests.Unit.Services;

using Moq;
using HackDemoAPI.Application.Interfaces.Repositories;
using HackDemoAPI.Application.Interfaces.Services;
using HackDemoAPI.Application.Services;
using HackDemoAPI.Application.Interfaces.IRepository;
using HackDemoAPI.Application.Interfaces.IService;
using HackDemoAPI.Application.Interfaces;
using HackDemoAPI.Application.DTO.Requests;
using HackDemoAPI.Application.DTO.Responses;
using HackDemoAPI.Application.Exceptions;
using HackDemoAPI.Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
/// <summary>
/// Unit tests for AuthService
/// </summary>
public class AuthServiceTests
{
    private Mock<IUserRepository>? _mockUserRepository;
    private Mock<IJwtTokenGenerator>? _mockJwtTokenGenerator;
    private Mock<IPasswordHasher>? _mockPasswordHasher;
    private IAuthService? _authService;
    private CancellationToken _cancellationToken;

    [TestInitialize]
    public void TestInitialize()
    {
        _mockUserRepository = new Mock<IUserRepository>();
        _mockJwtTokenGenerator = new Mock<IJwtTokenGenerator>();
        _mockPasswordHasher = new Mock<IPasswordHasher>();
        _authService = new AuthService(
            _mockUserRepository.Object,
            _mockPasswordHasher.Object,
            _mockJwtTokenGenerator.Object
        );
        _cancellationToken = CancellationToken.None;
    }

    [TestMethod]
    public void Constructor_ShouldNotThrow()
    {
        // Arrange & Act
        var service = new AuthService(
            _mockUserRepository!.Object,
            _mockPasswordHasher!.Object,
            _mockJwtTokenGenerator!.Object
        );

        // Assert
        Assert.IsNotNull(service);
    }

    #region Register Tests

    [TestMethod]
    public async Task RegisterAsync_WithValidRequest_ShouldCreateUserSuccessfully()
    {
        // Arrange
        var registerRequest = new UserRegisterRequest
        {
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            Password = "Password123!",
            Role = "Attendee"
        };

        _mockUserRepository!.Setup(x =>
            x.EmailExistsAsync(registerRequest.Email, _cancellationToken))
            .ReturnsAsync(false);

        _mockPasswordHasher!.Setup(x =>
            x.Hash(registerRequest.Password))
            .Returns("hashed_password");

        _mockUserRepository.Setup(x =>
            x.AddAsync(It.IsAny<User>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _authService!.RegisterAsync(registerRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);    
        Assert.IsTrue(result.UserId != Guid.Empty);

        _mockUserRepository.Verify(x =>
            x.EmailExistsAsync(registerRequest.Email, _cancellationToken), Times.Once);
        _mockPasswordHasher.Verify(x =>
            x.Hash(registerRequest.Password), Times.Once);
        _mockUserRepository.Verify(x =>
            x.AddAsync(It.IsAny<User>(), _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task RegisterAsync_WithExistingEmail_ShouldThrowApplicationException()
    {
        // Arrange
        var registerRequest = new UserRegisterRequest
        {
            FirstName = "Jane",
            LastName = "Doe",
            Email = "existing@example.com",
            Password = "Password123!",
            Role = "Attendee"
        };

        _mockUserRepository!.Setup(x =>
            x.EmailExistsAsync(registerRequest.Email, _cancellationToken))
            .ReturnsAsync(true);

        // Act & Assert
        try
        {
            await _authService!.RegisterAsync(registerRequest, _cancellationToken);
            Assert.Fail("ApplicationException should have been thrown");
        }
        catch (ApplicationException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task RegisterAsync_WithValidRequest_ShouldCallPasswordHasher()
    {
        // Arrange
        var registerRequest = new UserRegisterRequest
        {
            FirstName = "Bob",
            LastName = "Smith",
            Email = "bob.smith@example.com",
            Password = "SecurePassword123!",
            Role = "Organizer"
        };

        _mockUserRepository!.Setup(x =>
            x.EmailExistsAsync(registerRequest.Email, _cancellationToken))
            .ReturnsAsync(false);

        _mockPasswordHasher!.Setup(x =>
            x.Hash(registerRequest.Password))
            .Returns("hashed_password");

        _mockUserRepository.Setup(x =>
            x.AddAsync(It.IsAny<User>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _authService!.RegisterAsync(registerRequest, _cancellationToken);

        // Assert
        _mockPasswordHasher.Verify(x =>
            x.Hash(registerRequest.Password), Times.Once);
    }

    [TestMethod]
    public async Task RegisterAsync_ShouldSetCorrectUserProperties()
    {
        // Arrange
        var registerRequest = new UserRegisterRequest
        {
            FirstName = "Alice",
            LastName = "Johnson",
            Email = "alice@example.com",
            Password = "Password123!",
            Role = "Admin"
        };

        User capturedUser = null!;

        _mockUserRepository!.Setup(x =>
            x.EmailExistsAsync(registerRequest.Email, _cancellationToken))
            .ReturnsAsync(false);

        _mockPasswordHasher!.Setup(x =>
            x.Hash(It.IsAny<string>()))
            .Returns("hashed_password");

        _mockUserRepository.Setup(x =>
            x.AddAsync(It.IsAny<User>(), _cancellationToken))
            .Callback<User, CancellationToken>((user, ct) => capturedUser = user)
            .Returns(Task.CompletedTask);

        // Act
        await _authService!.RegisterAsync(registerRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(capturedUser);
        Assert.AreEqual(registerRequest.FirstName, capturedUser.FirstName);
        Assert.AreEqual(registerRequest.LastName, capturedUser.LastName);
        Assert.AreEqual(registerRequest.Email, capturedUser.Email);
        Assert.AreEqual(registerRequest.Role, capturedUser.Role);
        Assert.AreEqual("hashed_password", capturedUser.PasswordHash);
    }

    #endregion

    #region Login Tests

    [TestMethod]
    public async Task LoginAsync_WithValidCredentials_ShouldReturnLoginResponse()
    {
        // Arrange
        var loginRequest = new LoginRequest
        {
            Email = "test@example.com",
            Password = "Password123!"
        };

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = loginRequest.Email,
            PasswordHash = "hashed_password",
            Role = "Attendee",
            CreatedOnUtc = DateTime.UtcNow
        };

        _mockUserRepository!.Setup(x =>
            x.GetByEmailAsync(loginRequest.Email, _cancellationToken))
            .ReturnsAsync(user);

        _mockPasswordHasher!.Setup(x =>
            x.Verify(loginRequest.Password, user.PasswordHash))
            .Returns(true);

        _mockJwtTokenGenerator!.Setup(x =>
            x.GenerateToken(user))
            .Returns("test_access_token");

        _mockJwtTokenGenerator.Setup(x =>
            x.GenerateRefreshToken())
            .Returns("test_refresh_token");

        // Act
        var result = await _authService!.LoginAsync(loginRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("test_access_token", result.AccessToken);
        Assert.AreEqual("test_refresh_token", result.RefreshToken);
        Assert.AreEqual(user.Role, result.Role);

        _mockUserRepository.Verify(x =>
            x.GetByEmailAsync(loginRequest.Email, _cancellationToken), Times.Once);
        _mockPasswordHasher.Verify(x =>
            x.Verify(loginRequest.Password, user.PasswordHash), Times.Once);
        _mockJwtTokenGenerator.Verify(x =>
            x.GenerateToken(user), Times.Once);
        _mockJwtTokenGenerator.Verify(x =>
            x.GenerateRefreshToken(), Times.Once);
    }

    [TestMethod]
    public async Task LoginAsync_WithNonExistentEmail_ShouldThrowUnauthorizedException()
    {
        // Arrange
        var loginRequest = new LoginRequest
        {
            Email = "nonexistent@example.com",
            Password = "Password123!"
        };

        _mockUserRepository!.Setup(x =>
            x.GetByEmailAsync(loginRequest.Email, _cancellationToken))
            .ReturnsAsync((User)null!);

        // Act & Assert
        try
        {
            await _authService!.LoginAsync(loginRequest, _cancellationToken);
            Assert.Fail("UnauthorizedAccessException should have been thrown");
        }
        catch (UnauthorizedAccessException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task LoginAsync_WithInvalidPassword_ShouldThrowUnauthorizedException()
    {
        // Arrange
        var loginRequest = new LoginRequest
        {
            Email = "test@example.com",
            Password = "WrongPassword"
        };

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = loginRequest.Email,
            PasswordHash = "hashed_password",
            Role = "Attendee",
            CreatedOnUtc = DateTime.UtcNow
        };

        _mockUserRepository!.Setup(x =>
            x.GetByEmailAsync(loginRequest.Email, _cancellationToken))
            .ReturnsAsync(user);

        _mockPasswordHasher!.Setup(x =>
            x.Verify(loginRequest.Password, user.PasswordHash))
            .Returns(false);

        // Act & Assert
        try
        {
            await _authService!.LoginAsync(loginRequest, _cancellationToken);
            Assert.Fail("UnauthorizedAccessException should have been thrown");
        }
        catch (UnauthorizedAccessException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task LoginAsync_ShouldVerifyPasswordWithCorrectHash()
    {
        // Arrange
        var loginRequest = new LoginRequest
        {
            Email = "test@example.com",
            Password = "Password123!"
        };

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = loginRequest.Email,
            PasswordHash = "hashed_password",
            Role = "Attendee",
            CreatedOnUtc = DateTime.UtcNow
        };

        _mockUserRepository!.Setup(x =>
            x.GetByEmailAsync(loginRequest.Email, _cancellationToken))
            .ReturnsAsync(user);

        _mockPasswordHasher!.Setup(x =>
            x.Verify(loginRequest.Password, user.PasswordHash))
            .Returns(true);

        _mockJwtTokenGenerator!.Setup(x =>
            x.GenerateToken(user))
            .Returns("test_access_token");

        _mockJwtTokenGenerator.Setup(x =>
            x.GenerateRefreshToken())
            .Returns("test_refresh_token");

        // Act
        await _authService!.LoginAsync(loginRequest, _cancellationToken);

        // Assert
        _mockPasswordHasher.Verify(x =>
            x.Verify(loginRequest.Password, user.PasswordHash), Times.Once);
    }

    #endregion

    #region RefreshToken Tests

    [TestMethod]
    public async Task RefreshTokenAsync_WithValidToken_ShouldReturnNewTokens()
    {
        // Arrange
        string refreshToken = "valid_refresh_token";

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            PasswordHash = "hashed_password",
            Role = "Attendee",
            CreatedOnUtc = DateTime.UtcNow,
            RefreshToken = refreshToken,
            RefreshTokenExpiry = DateTime.UtcNow.AddHours(1)
        };

        _mockUserRepository!.Setup(x =>
            x.GetByRefreshTokenAsync(refreshToken, _cancellationToken))
            .ReturnsAsync(user);

        _mockJwtTokenGenerator!.Setup(x =>
            x.GenerateToken(user))
            .Returns("new_access_token");

        _mockJwtTokenGenerator.Setup(x =>
            x.GenerateRefreshToken())
            .Returns("new_refresh_token");

        _mockUserRepository.Setup(x =>
            x.UpdateAsync(It.IsAny<User>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _authService!.RefreshTokenAsync(refreshToken, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("new_access_token", result.AccessToken);
        Assert.AreEqual("new_refresh_token", result.RefreshToken);

        _mockUserRepository.Verify(x =>
            x.GetByRefreshTokenAsync(refreshToken, _cancellationToken), Times.Once);
        _mockJwtTokenGenerator.Verify(x =>
            x.GenerateToken(user), Times.Once);
        _mockJwtTokenGenerator.Verify(x =>
            x.GenerateRefreshToken(), Times.Once);
        _mockUserRepository.Verify(x =>
            x.UpdateAsync(It.IsAny<User>(), _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task RefreshTokenAsync_WithInvalidToken_ShouldThrowUnauthorizedException()
    {
        // Arrange
        string refreshToken = "invalid_refresh_token";

        _mockUserRepository!.Setup(x =>
            x.GetByRefreshTokenAsync(refreshToken, _cancellationToken))
            .ReturnsAsync((User)null!);

        // Act & Assert
        try
        {
            await _authService!.RefreshTokenAsync(refreshToken, _cancellationToken);
            Assert.Fail("UnauthorizedAccessException should have been thrown");
        }
        catch (UnauthorizedAccessException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task RefreshTokenAsync_WithExpiredToken_ShouldThrowUnauthorizedException()
    {
        // Arrange
        string refreshToken = "expired_refresh_token";

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            PasswordHash = "hashed_password",
            Role = "Attendee",
            CreatedOnUtc = DateTime.UtcNow,
            RefreshToken = refreshToken,
            RefreshTokenExpiry = DateTime.UtcNow.AddSeconds(-1) // Expired
        };

        _mockUserRepository!.Setup(x =>
            x.GetByRefreshTokenAsync(refreshToken, _cancellationToken))
            .ReturnsAsync(user);

        // Act & Assert
        try
        {
            await _authService!.RefreshTokenAsync(refreshToken, _cancellationToken);
            Assert.Fail("UnauthorizedAccessException should have been thrown");
        }
        catch (UnauthorizedAccessException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task RefreshTokenAsync_ShouldUpdateUserRefreshToken()
    {
        // Arrange
        string refreshToken = "valid_refresh_token";

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            PasswordHash = "hashed_password",
            Role = "Attendee",
            CreatedOnUtc = DateTime.UtcNow,
            RefreshToken = refreshToken,
            RefreshTokenExpiry = DateTime.UtcNow.AddHours(1)
        };

        User capturedUser = null!;

        _mockUserRepository!.Setup(x =>
            x.GetByRefreshTokenAsync(refreshToken, _cancellationToken))
            .ReturnsAsync(user);

        _mockJwtTokenGenerator!.Setup(x =>
            x.GenerateToken(user))
            .Returns("new_access_token");

        _mockJwtTokenGenerator.Setup(x =>
            x.GenerateRefreshToken())
            .Returns("new_refresh_token");

        _mockUserRepository.Setup(x =>
            x.UpdateAsync(It.IsAny<User>(), _cancellationToken))
            .Callback<User, CancellationToken>((u, ct) => capturedUser = u)
            .Returns(Task.CompletedTask);

        // Act
        await _authService!.RefreshTokenAsync(refreshToken, _cancellationToken);

        // Assert
        Assert.IsNotNull(capturedUser);
        Assert.AreEqual("new_refresh_token", capturedUser.RefreshToken);
    }

    #endregion

    #region ForgotPassword Tests

    [TestMethod]
    public async Task ForgotPasswordAsync_WithValidRequest_ShouldUpdatePassword()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "test@example.com",
            NewPassword = "NewPassword123!"
        };

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = forgotPasswordRequest.Email,
            PasswordHash = "old_hashed_password",
            Role = "Attendee",
            CreatedOnUtc = DateTime.UtcNow
        };

        _mockUserRepository!.Setup(x =>
            x.GetByEmailAsync(forgotPasswordRequest.Email, _cancellationToken))
            .ReturnsAsync(user);

        _mockPasswordHasher!.Setup(x =>
            x.Hash(forgotPasswordRequest.NewPassword))
            .Returns("new_hashed_password");

        _mockUserRepository.Setup(x =>
            x.UpdateAsync(It.IsAny<User>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _authService!.ForgotPasswordAsync(forgotPasswordRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.Success);

        _mockUserRepository.Verify(x =>
            x.GetByEmailAsync(forgotPasswordRequest.Email, _cancellationToken), Times.Once);
        _mockPasswordHasher.Verify(x =>
            x.Hash(forgotPasswordRequest.NewPassword), Times.Once);
        _mockUserRepository.Verify(x =>
            x.UpdateAsync(It.IsAny<User>(), _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task ForgotPasswordAsync_WithNullEmail_ShouldThrowValidationException()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = null!,
            NewPassword = "NewPassword123!"
        };

        // Act & Assert
        try
        {
            await _authService!.ForgotPasswordAsync(forgotPasswordRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task ForgotPasswordAsync_WithEmptyEmail_ShouldThrowValidationException()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = string.Empty,
            NewPassword = "NewPassword123!"
        };

        // Act & Assert
        try
        {
            await _authService!.ForgotPasswordAsync(forgotPasswordRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task ForgotPasswordAsync_WithNullPassword_ShouldThrowValidationException()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "test@example.com",
            NewPassword = null!
        };

        // Act & Assert
        try
        {
            await _authService!.ForgotPasswordAsync(forgotPasswordRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task ForgotPasswordAsync_WithEmptyPassword_ShouldThrowValidationException()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "test@example.com",
            NewPassword = string.Empty
        };

        // Act & Assert
        try
        {
            await _authService!.ForgotPasswordAsync(forgotPasswordRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task ForgotPasswordAsync_WithNonExistentEmail_ShouldThrowNotFoundException()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "nonexistent@example.com",
            NewPassword = "NewPassword123!"
        };

        _mockUserRepository!.Setup(x =>
            x.GetByEmailAsync(forgotPasswordRequest.Email, _cancellationToken))
            .ReturnsAsync((User)null!);

        // Act & Assert
        try
        {
            await _authService!.ForgotPasswordAsync(forgotPasswordRequest, _cancellationToken);
            Assert.Fail("NotFoundException should have been thrown");
        }
        catch (NotFoundException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task ForgotPasswordAsync_ShouldHashNewPassword()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "test@example.com",
            NewPassword = "NewPassword123!"
        };

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = forgotPasswordRequest.Email,
            PasswordHash = "old_hashed_password",
            Role = "Attendee",
            CreatedOnUtc = DateTime.UtcNow
        };

        _mockUserRepository!.Setup(x =>
            x.GetByEmailAsync(forgotPasswordRequest.Email, _cancellationToken))
            .ReturnsAsync(user);

        _mockPasswordHasher!.Setup(x =>
            x.Hash(forgotPasswordRequest.NewPassword))
            .Returns("new_hashed_password");

        _mockUserRepository.Setup(x =>
            x.UpdateAsync(It.IsAny<User>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _authService!.ForgotPasswordAsync(forgotPasswordRequest, _cancellationToken);

        // Assert
        _mockPasswordHasher.Verify(x =>
            x.Hash(forgotPasswordRequest.NewPassword), Times.Once);
    }

    [TestMethod]
    public async Task ForgotPasswordAsync_ShouldUpdateUserPassword()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "test@example.com",
            NewPassword = "NewPassword123!"
        };

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = forgotPasswordRequest.Email,
            PasswordHash = "old_hashed_password",
            Role = "Attendee",
            CreatedOnUtc = DateTime.UtcNow
        };

        User capturedUser = null!;

        _mockUserRepository!.Setup(x =>
            x.GetByEmailAsync(forgotPasswordRequest.Email, _cancellationToken))
            .ReturnsAsync(user);

        _mockPasswordHasher!.Setup(x =>
            x.Hash(forgotPasswordRequest.NewPassword))
            .Returns("new_hashed_password");

        _mockUserRepository.Setup(x =>
            x.UpdateAsync(It.IsAny<User>(), _cancellationToken))
            .Callback<User, CancellationToken>((u, ct) => capturedUser = u)
            .Returns(Task.CompletedTask);

        // Act
        await _authService!.ForgotPasswordAsync(forgotPasswordRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(capturedUser);
        Assert.AreEqual("new_hashed_password", capturedUser.PasswordHash);
    }

    #endregion
}
