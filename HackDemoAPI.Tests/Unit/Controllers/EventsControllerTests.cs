namespace HackDemoAPI.Tests.Unit.Controllers;

using Moq;
using HackDemoAPI.Application.Interfaces.Services;
using HackDemoAPI.Presentation.Controllers;
using HackDemoAPI.Application.Interfaces.IService;

[TestClass]
/// <summary>
/// Unit tests for EventsController
/// </summary>
public class EventsControllerTests
{
    private readonly Mock<IEventService> _mockEventService;
    private readonly EventsController _controller;

    public EventsControllerTests()
    {
        _mockEventService = new Mock<IEventService>();
        _controller = new EventsController(_mockEventService.Object);
    }

    [TestMethod]
    public void Constructor_ShouldNotThrow()
    {
        // This test verifies the controller can be instantiated
        Assert.IsNotNull(_controller);
    }
}
