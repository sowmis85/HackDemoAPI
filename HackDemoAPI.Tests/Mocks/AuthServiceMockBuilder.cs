namespace HackDemoAPI.Tests.Mocks;

using HackDemoAPI.Application.DTO.Requests;
using HackDemoAPI.Application.DTO.Responses;
using HackDemoAPI.Application.Interfaces.IService;
using HackDemoAPI.Application.Interfaces.Services;
using Moq;

/// <summary>
/// Mock builder for IAuthService
/// </summary>
public class AuthServiceMockBuilder
{
    private readonly Mock<IAuthService> _mock;

    public AuthServiceMockBuilder()
    {
        _mock = new Mock<IAuthService>();
    }

    public Mock<IAuthService> Build()
    {
        return _mock;
    }

    public AuthServiceMockBuilder WithLogin(LoginRequest request, LoginResponse response)
    {
        _mock.Setup(x => x.LoginAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        return this;
    }

    public AuthServiceMockBuilder WithRegisterUser(UserRegisterRequest request, AuthResponse response)
    {
        _mock.Setup(x => x.RegisterAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        return this;
    }

    public AuthServiceMockBuilder WithRefreshToken(string refreshToken, AuthResponse response)
    {
        _mock.Setup(x => x.RefreshTokenAsync(refreshToken, It.IsAny<CancellationToken>()));          
        return this;
    }
}
