namespace HackDemoAPI.Tests.Unit.Controllers;

using Moq;
using HackDemoAPI.Application.Interfaces.Services;
using HackDemoAPI.Presentation.Controllers;
using HackDemoAPI.Application.Interfaces.IService;

[TestClass]
/// <summary>
/// Unit tests for RegistrationsController
/// </summary>
public class RegistrationsControllerTests
{
    private readonly Mock<IRegistrationService> _mockRegistrationService;
    private readonly RegistrationsController _controller;

    public RegistrationsControllerTests()
    {
        _mockRegistrationService = new Mock<IRegistrationService>();
        _controller = new RegistrationsController(_mockRegistrationService.Object);
    }

    [TestMethod]
    public void Constructor_ShouldNotThrow()
    {
        // This test verifies the controller can be instantiated
        Assert.IsNotNull(_controller);
    }
}
