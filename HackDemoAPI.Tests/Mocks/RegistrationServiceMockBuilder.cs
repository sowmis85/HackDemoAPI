namespace HackDemoAPI.Tests.Mocks;

using HackDemoAPI.Application.DTO.Requests;
using HackDemoAPI.Application.DTO.Responses;
using HackDemoAPI.Application.Interfaces.IService;
using HackDemoAPI.Application.Interfaces.Services;
using Moq;
using System.Threading;

/// <summary>
/// Mock builder for IRegistrationService
/// </summary>
public class RegistrationServiceMockBuilder
{
    private readonly Mock<IRegistrationService> _mock;
    private CancellationToken _cancellationToken;

    public RegistrationServiceMockBuilder()
    {
        _mock = new Mock<IRegistrationService>();
        _cancellationToken = CancellationToken.None;
    }

    public Mock<IRegistrationService> Build()
    {
        return _mock;
    }

    public RegistrationServiceMockBuilder WithRegisterForEvent(string eventId, EventRegistrationRequest request, EventRegistrationResponse response)
    {
        _mock.Setup(x => x.RegisterAsync(eventId, request, _cancellationToken))
            .ReturnsAsync(response);
        return this;
    }

    public RegistrationServiceMockBuilder WithCancelRegistration(string registrationId, CancelRegistrationResponse response)
    {
        _mock.Setup(x => x.CancelEventRegisterAsync(registrationId, _cancellationToken))
            .ReturnsAsync(response);
        return this;
    }

    public RegistrationServiceMockBuilder WithGetUserEventRegistrations(string userId, List<UserEventRegisResponse> response)
    {
        _mock.Setup(x => x.GetRegistrationsByUserIdAsync(userId, _cancellationToken))
            .ReturnsAsync(response);
        return this;
    }
}
