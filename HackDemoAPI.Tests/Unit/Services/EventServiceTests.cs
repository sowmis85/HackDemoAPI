namespace HackDemoAPI.Tests.Unit.Services;

using Moq;
using Unit;
using HackDemoAPI.Application.Interfaces.Repositories;
using HackDemoAPI.Application.Interfaces.Services;
using HackDemoAPI.Application.Services;
using HackDemoAPI.Application.Interfaces.IRepository;
using HackDemoAPI.Application.Interfaces.IService;

[TestClass]
/// <summary>
/// Unit tests for EventService
/// </summary>
public class EventServiceTests
{
    private readonly Mock<IEventRepository> _mockEventRepository;
    private readonly IEventService _eventService;

    public EventServiceTests()
    {
        _mockEventRepository = new Mock<IEventRepository>();
        _eventService = new EventService(_mockEventRepository.Object);
    }

    [TestMethod]
    public void Constructor_ShouldNotThrow()
    {
        // This test verifies the service can be instantiated
        Assert.IsNotNull(_eventService);
    }
}
