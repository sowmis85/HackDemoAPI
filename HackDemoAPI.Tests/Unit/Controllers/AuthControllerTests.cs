namespace HackDemoAPI.Tests.Unit.Controllers;

using Moq;
using HackDemoAPI.Application.Interfaces.Services;
using HackDemoAPI.Presentation.Controllers;
using HackDemoAPI.Application.Interfaces.IService;
using HackDemoAPI.Application.DTO.Requests;
using HackDemoAPI.Application.DTO.Responses;
using HackDemoAPI.Application.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.AspNetCore.Mvc;

[TestClass]
/// <summary>
/// Unit tests for AuthController
/// </summary>
public class AuthControllerTests
{
    private Mock<IAuthService>? _mockAuthService;
    private AuthController? _controller;
    private Mock<ILogger<AuthController>>? _mockLogger;
    private CancellationToken _cancellationToken;

    [TestInitialize]
    public void TestInitialize()
    {
        _mockAuthService = new Mock<IAuthService>();
        _mockLogger = new Mock<ILogger<AuthController>>();
        _controller = new AuthController(_mockAuthService.Object, _mockLogger.Object);
        _cancellationToken = CancellationToken.None;
    }

    [TestMethod]
    public void Constructor_ShouldNotThrow()
    {
        // Arrange & Act
        var controller = new AuthController(_mockAuthService!.Object, _mockLogger!.Object);

        // Assert
        Assert.IsNotNull(controller);
    }

    #region Login Tests

    [TestMethod]
    public async Task Login_WithValidCredentials_ShouldReturnOkWithToken()
    {
        // Arrange
        var loginRequest = new LoginRequest
        {
            Email = "test@example.com",
            Password = "Password123!"
        };

        var loginResponse = new LoginResponse
        {
            AccessToken = "test_access_token",
            RefreshToken = "test_refresh_token",
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            UserId = "admin@example.com",
            Role = "Attendee",
            Success = true,
            Message = "Login successful"
        };

        _mockAuthService!.Setup(x =>
            x.LoginAsync(It.IsAny<LoginRequest>(), _cancellationToken))
            .ReturnsAsync(loginResponse);

        // Act
        var result = await _controller!.Login(loginRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(OkObjectResult));

        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);

        var returnedResponse = okResult.Value as LoginResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.AreEqual("test_access_token", returnedResponse.AccessToken);
        Assert.IsTrue(returnedResponse.Success);

        _mockAuthService.Verify(x =>
            x.LoginAsync(It.IsAny<LoginRequest>(), _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
    {
        // Arrange
        var loginRequest = new LoginRequest
        {
            Email = "test@example.com",
            Password = "WrongPassword"
        };

        _mockAuthService!.Setup(x =>
            x.LoginAsync(It.IsAny<LoginRequest>(), _cancellationToken))
            .ThrowsAsync(new UnauthorizedAccessException("Invalid credentials"));

        // Act
        var result = await _controller!.Login(loginRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(UnauthorizedObjectResult));

        var unauthorizedResult = result as UnauthorizedObjectResult;
        Assert.IsNotNull(unauthorizedResult);
        Assert.AreEqual(401, unauthorizedResult.StatusCode);

        var returnedResponse = unauthorizedResult.Value as LoginResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    [TestMethod]
    public async Task Login_WithValidationException_ShouldReturnBadRequest()
    {
        // Arrange
        var loginRequest = new LoginRequest
        {
            Email = "invalid-email",
            Password = "Password123!"
        };

        _mockAuthService!.Setup(x =>
            x.LoginAsync(It.IsAny<LoginRequest>(), _cancellationToken))
            .ThrowsAsync(new ValidationException("Invalid email format"));

        // Act
        var result = await _controller!.Login(loginRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(BadRequestObjectResult));

        var badRequestResult = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequestResult);
        Assert.AreEqual(400, badRequestResult.StatusCode);

        var returnedResponse = badRequestResult.Value as LoginResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    #endregion
    #region Register Tests

    [TestMethod]
    public async Task Register_WithValidData_ShouldReturnOkWithUserId()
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

        var registerResponse = new AuthResponse
        {
            UserId = Guid.NewGuid(),
            Message = "User registered successfully",
            Success = true
        };

        _mockAuthService!.Setup(x =>
            x.RegisterAsync(It.IsAny<UserRegisterRequest>(), _cancellationToken))
            .ReturnsAsync(registerResponse);

        // Act
        var result = await _controller!.Register(registerRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(OkObjectResult));

        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);

        var returnedResponse = okResult.Value as AuthResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsTrue(returnedResponse.Success);
        Assert.AreNotEqual(Guid.Empty, returnedResponse.UserId);

        _mockAuthService.Verify(x =>
            x.RegisterAsync(It.IsAny<UserRegisterRequest>(), _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task Register_WithExistingEmail_ShouldReturnConflict()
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

        _mockAuthService!.Setup(x =>
            x.RegisterAsync(It.IsAny<UserRegisterRequest>(), _cancellationToken))
            .ThrowsAsync(new ApplicationException("Email already exists"));

        // Act
        var result = await _controller!.Register(registerRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(ConflictObjectResult));

        var conflictResult = result as ConflictObjectResult;
        Assert.IsNotNull(conflictResult);
        Assert.AreEqual(409, conflictResult.StatusCode);

        var returnedResponse = conflictResult.Value as AuthResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    [TestMethod]
    public async Task Register_WithValidationException_ShouldReturnBadRequest()
    {
        // Arrange
        var registerRequest = new UserRegisterRequest
        {
            FirstName = "",
            LastName = "Doe",
            Email = "test@example.com",
            Password = "weak",
            Role = "Attendee"
        };

        _mockAuthService!.Setup(x =>
            x.RegisterAsync(It.IsAny<UserRegisterRequest>(), _cancellationToken))
            .ThrowsAsync(new ValidationException("First name is required"));

        // Act
        var result = await _controller!.Register(registerRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(BadRequestObjectResult));

        var badRequestResult = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequestResult);
        Assert.AreEqual(400, badRequestResult.StatusCode);

        var returnedResponse = badRequestResult.Value as AuthResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    [TestMethod]
    public async Task Register_WithGenericException_ShouldReturnInternalServerError()
    {
        // Arrange
        var registerRequest = new UserRegisterRequest
        {
            FirstName = "John",
            LastName = "Doe",
            Email = "john@example.com",
            Password = "Password123!",
            Role = "Attendee"
        };

        _mockAuthService!.Setup(x =>
            x.RegisterAsync(It.IsAny<UserRegisterRequest>(), _cancellationToken))
            .ThrowsAsync(new Exception("Unexpected error occurred"));

        // Act
        var result = await _controller!.Register(registerRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(ObjectResult));

        var objectResult = result as ObjectResult;
        Assert.IsNotNull(objectResult);
        Assert.AreEqual(500, objectResult.StatusCode);

        var returnedResponse = objectResult.Value as AuthResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    #endregion

    #region RefreshToken Tests

    [TestMethod]
    public async Task RefreshToken_WithValidToken_ShouldReturnOkWithNewToken()
    {
        // Arrange
        var refreshTokenRequest = new RefreshTokenRequest
        {
            RefreshToken = "valid_refresh_token"
        };

        var refreshResponse = new LoginResponse
        {
            AccessToken = "new_access_token",
            RefreshToken = "new_refresh_token",
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            Success = true,
            Message = "Token refreshed successfully"
        };

        _mockAuthService!.Setup(x =>
            x.RefreshTokenAsync(It.IsAny<string>(), _cancellationToken))
            .ReturnsAsync(refreshResponse);

        // Act
        var result = await _controller!.RefreshToken(refreshTokenRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(OkObjectResult));

        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);

        var returnedResponse = okResult.Value as LoginResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.AreEqual("new_access_token", returnedResponse.AccessToken);
        Assert.IsTrue(returnedResponse.Success);

        _mockAuthService.Verify(x =>
            x.RefreshTokenAsync(It.IsAny<string>(), _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task RefreshToken_WithNullRefreshToken_ShouldReturnBadRequest()
    {
        // Arrange
        var refreshTokenRequest = new RefreshTokenRequest
        {
            RefreshToken = null!
        };

        // Act
        var result = await _controller!.RefreshToken(refreshTokenRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(BadRequestObjectResult));

        var badRequestResult = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequestResult);
        Assert.AreEqual(400, badRequestResult.StatusCode);

        var returnedResponse = badRequestResult.Value as LoginResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);

        _mockAuthService!.Verify(x =>
            x.RefreshTokenAsync(It.IsAny<string>(), _cancellationToken), Times.Never);
    }

    [TestMethod]
    public async Task RefreshToken_WithEmptyRefreshToken_ShouldReturnBadRequest()
    {
        // Arrange
        var refreshTokenRequest = new RefreshTokenRequest
        {
            RefreshToken = string.Empty
        };

        // Act
        var result = await _controller!.RefreshToken(refreshTokenRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(BadRequestObjectResult));

        var badRequestResult = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequestResult);
        Assert.AreEqual(400, badRequestResult.StatusCode);

        var returnedResponse = badRequestResult.Value as LoginResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);

        _mockAuthService!.Verify(x =>
            x.RefreshTokenAsync(It.IsAny<string>(), _cancellationToken), Times.Never);
    }

    [TestMethod]
    public async Task RefreshToken_WithInvalidToken_ShouldReturnUnauthorized()
    {
        // Arrange
        var refreshTokenRequest = new RefreshTokenRequest
        {
            RefreshToken = "invalid_or_expired_token"
        };

        _mockAuthService!.Setup(x =>
            x.RefreshTokenAsync(It.IsAny<string>(), _cancellationToken))
            .ThrowsAsync(new UnauthorizedAccessException("Token expired or invalid"));

        // Act
        var result = await _controller!.RefreshToken(refreshTokenRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(UnauthorizedObjectResult));

        var unauthorizedResult = result as UnauthorizedObjectResult;
        Assert.IsNotNull(unauthorizedResult);
        Assert.AreEqual(401, unauthorizedResult.StatusCode);

        var returnedResponse = unauthorizedResult.Value as LoginResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    [TestMethod]
    public async Task RefreshToken_WithValidationException_ShouldReturnBadRequest()
    {
        // Arrange
        var refreshTokenRequest = new RefreshTokenRequest
        {
            RefreshToken = "some_token"
        };

        _mockAuthService!.Setup(x =>
            x.RefreshTokenAsync(It.IsAny<string>(), _cancellationToken))
            .ThrowsAsync(new ValidationException("Invalid token format"));

        // Act
        var result = await _controller!.RefreshToken(refreshTokenRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(BadRequestObjectResult));

        var badRequestResult = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequestResult);
        Assert.AreEqual(400, badRequestResult.StatusCode);
    }

    [TestMethod]
    public async Task RefreshToken_WithGenericException_ShouldReturnInternalServerError()
    {
        // Arrange
        var refreshTokenRequest = new RefreshTokenRequest
        {
            RefreshToken = "valid_token"
        };

        _mockAuthService!.Setup(x =>
            x.RefreshTokenAsync(It.IsAny<string>(), _cancellationToken))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _controller!.RefreshToken(refreshTokenRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(ObjectResult));

        var objectResult = result as ObjectResult;
        Assert.IsNotNull(objectResult);
        Assert.AreEqual(500, objectResult.StatusCode);

        var returnedResponse = objectResult.Value as LoginResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    #endregion

    #region ForgotPassword Tests

    [TestMethod]
    public async Task ForgotPassword_WithValidEmail_ShouldReturnOk()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "test@example.com"
        };

        var forgotPasswordResponse = new AuthResponse
        {
            Message = "Password reset link sent to email",
            Success = true
        };

        _mockAuthService!.Setup(x =>
            x.ForgotPasswordAsync(It.IsAny<ForgetPwdRequest>(), _cancellationToken))
            .ReturnsAsync(forgotPasswordResponse);

        // Act
        var result = await _controller!.ForgotPassword(forgotPasswordRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(OkObjectResult));

        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);

        var returnedResponse = okResult.Value as AuthResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsTrue(returnedResponse.Success);

        _mockAuthService.Verify(x =>
            x.ForgotPasswordAsync(It.IsAny<ForgetPwdRequest>(), _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task ForgotPassword_WithNonExistentEmail_ShouldReturnNotFound()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "nonexistent@example.com"
        };

        _mockAuthService!.Setup(x =>
            x.ForgotPasswordAsync(It.IsAny<ForgetPwdRequest>(), _cancellationToken))
            .ThrowsAsync(new NotFoundException("Email not found"));

        // Act
        var result = await _controller!.ForgotPassword(forgotPasswordRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));

        var notFoundResult = result as NotFoundObjectResult;
        Assert.IsNotNull(notFoundResult);
        Assert.AreEqual(404, notFoundResult.StatusCode);

        var returnedResponse = notFoundResult.Value as AuthResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    [TestMethod]
    public async Task ForgotPassword_WithValidationException_ShouldReturnBadRequest()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "invalid-email-format"
        };

        _mockAuthService!.Setup(x =>
            x.ForgotPasswordAsync(It.IsAny<ForgetPwdRequest>(), _cancellationToken))
            .ThrowsAsync(new ValidationException("Invalid email format"));

        // Act
        var result = await _controller!.ForgotPassword(forgotPasswordRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(BadRequestObjectResult));

        var badRequestResult = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequestResult);
        Assert.AreEqual(400, badRequestResult.StatusCode);

        var returnedResponse = badRequestResult.Value as AuthResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    [TestMethod]
    public async Task ForgotPassword_WithGenericException_ShouldReturnInternalServerError()
    {
        // Arrange
        var forgotPasswordRequest = new ForgetPwdRequest
        {
            Email = "test@example.com"
        };

        _mockAuthService!.Setup(x =>
            x.ForgotPasswordAsync(It.IsAny<ForgetPwdRequest>(), _cancellationToken))
            .ThrowsAsync(new Exception("Email service unavailable"));

        // Act
        var result = await _controller!.ForgotPassword(forgotPasswordRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType(result, typeof(ObjectResult));

        var objectResult = result as ObjectResult;
        Assert.IsNotNull(objectResult);
        Assert.AreEqual(500, objectResult.StatusCode);

        var returnedResponse = objectResult.Value as AuthResponse;
        Assert.IsNotNull(returnedResponse);
        Assert.IsFalse(returnedResponse.Success);
    }

    #endregion
}
