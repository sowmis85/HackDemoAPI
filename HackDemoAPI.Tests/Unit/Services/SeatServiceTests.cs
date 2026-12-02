namespace HackDemoAPI.Tests.Unit.Services;

using Moq;
using HackDemoAPI.Application.Interfaces.Services;
using HackDemoAPI.Application.Services;
using HackDemoAPI.Application.Interfaces.IRepository;
using HackDemoAPI.Application.Interfaces.IService;
using HackDemoAPI.Application.Interfaces.Repositories;

[TestClass]
/// <summary>
/// Unit tests for SeatService
/// </summary>
public class SeatServiceTests
{
    private readonly Mock<IEventRepository> _mockEventRepository;
    private readonly Mock<IRegistrationRepository> _mockRegistrationRepository;
    private readonly Mock<IIdempotencyRepository> _mockIdempotencyRepository;
    private readonly Mock<IWorkflowRepository> _mockWorkflowRepository;
    private readonly ISeatService _seatService;

    public SeatServiceTests()
    {
        _mockEventRepository = new Mock<IEventRepository>();
        _mockRegistrationRepository = new Mock<IRegistrationRepository>();
        _mockIdempotencyRepository = new Mock<IIdempotencyRepository>();
        _mockWorkflowRepository = new Mock<IWorkflowRepository>();
        _seatService = new SeatService(
            _mockEventRepository.Object,
            _mockRegistrationRepository.Object,
            _mockIdempotencyRepository.Object,
            _mockWorkflowRepository.Object
        );
    }

    [TestMethod]
    public void Constructor_ShouldNotThrow()
    {
        // This test verifies the service can be instantiated
        Assert.IsNotNull(_seatService);
    }
}
