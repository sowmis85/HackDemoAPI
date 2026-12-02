namespace HackDemoAPI.Tests.Integration;

using Moq;
using HackDemoAPI.Application.DTO.Events;
using HackDemoAPI.Application.DTO.Requests;
using HackDemoAPI.Application.DTO.Responses;
using HackDemoAPI.Application.Interfaces;
using HackDemoAPI.Application.Services;
using HackDemoAPI.Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using HackDemoAPI.Application.Interfaces.IRepository;

[TestClass]
/// <summary>
/// Integration tests for the entire Event management workflow
/// </summary>
public class EventManagementWorkflowTests : BaseTest
{
    private Mock<IEventRepository>? _mockEventRepository;
    private EventService? _eventService;
    private EventFixture? _eventFixture;
    private CancellationToken _cancellationToken;

    [TestInitialize]
    public void TestInitialize()
    {
        // Initialize mocks and fixtures
        _mockEventRepository = new Mock<IEventRepository>();
        _eventService = new EventService(_mockEventRepository.Object);
        _eventFixture = new EventFixture();
        _cancellationToken = CancellationToken.None;
    }

    [TestMethod]
    public async Task WorkflowTest_ShouldExecuteSuccessfully()
    {
        // Arrange
        var testEventTitle = "Tech Conference 2024";
        var testEventCapacity = 100;
        var createdBy = "admin@example.com";

        // Create test event data
        var createEventRequest = new CRUDEventRequest
        {
            Title = testEventTitle,
            Description = "Annual technology conference",
            Category = "Conference",
            StartDate = DateTime.UtcNow.AddDays(10),
            EndDate = DateTime.UtcNow.AddDays(12),
            Capacity = testEventCapacity,
            Location= "Convention Center, City A"
        };

        // Setup mock for get all events (used in CreateAsync to generate event ID)
        _mockEventRepository!.Setup(x =>
            x.GetAllAsync(_cancellationToken))
            .ReturnsAsync(new List<Event>());

        // Setup mock for create event
        _mockEventRepository.Setup(x =>
            x.CreateEventAsync(It.IsAny<Event>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        // Step 1: Create event
        var createResponse = await _eventService!.CreateAsync(createEventRequest, createdBy, _cancellationToken);
        var generatedEventId = createResponse.EventId;

        _mockEventRepository.Verify(x => x.CreateEventAsync(It.IsAny<Event>(), _cancellationToken), Times.Once);

        // Create the retrieved event with the generated event ID
        var retrievedEvent = _eventFixture!.GenerateEventWithProperties(testEventTitle, testEventCapacity);
        retrievedEvent.EventId = generatedEventId;

        _mockEventRepository.Setup(x =>
            x.GetByIdAsync(generatedEventId, _cancellationToken))
            .ReturnsAsync(retrievedEvent);

        // Setup mock for get all events
        var eventListResponse = new EventListResponse
        {
            Events = new List<Event> { retrievedEvent },
            TotalRecords = 1,
            PageNumber = 1,
            PageSize = 10,
            TotalPages = 1
        };

        var searchRequest = new EventSearchRequest();
        _mockEventRepository.Setup(x =>
            x.GetEventsAsync(It.IsAny<EventSearchRequest>(), _cancellationToken))
            .ReturnsAsync(eventListResponse);

        // Setup mock for update event
        _mockEventRepository.Setup(x =>
            x.UpdateAsync(It.IsAny<Event>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        // Setup mock for delete event
        _mockEventRepository.Setup(x =>
            x.DeleteAsync(generatedEventId, _cancellationToken))
            .Returns(Task.CompletedTask);

        // Step 2: Retrieve created event
        var retrievedEventDetails = await _eventService.GetEventByIdAsync(generatedEventId, _cancellationToken);

        // Step 3: Get all events
        var allEvents = await _eventService.GetEventsAsync(searchRequest, _cancellationToken);

        // Step 4: Update event
        var updateEventRequest = new CRUDEventRequest
        {
            Title = testEventTitle,
            Description = "Updated event description",
            Category = "Conference",
            StartDate = createEventRequest.StartDate,
            EndDate = createEventRequest.EndDate,
            Capacity = 150,
            Location = "Chennai"
        };
        await _eventService.UpdateAsync(generatedEventId, updateEventRequest, _cancellationToken);

        // Step 5: Delete event
        await _eventService.DeleteAsync(generatedEventId, _cancellationToken);

        // Assert
        Assert.IsNotNull(retrievedEventDetails, "Event should be retrieved successfully");
        Assert.AreEqual(testEventTitle, retrievedEventDetails.Title, "Event title should match");
        Assert.AreEqual(testEventCapacity, retrievedEventDetails.Capacity, "Event capacity should match");

        Assert.IsNotNull(allEvents, "Event list should be retrieved successfully");
        Assert.AreEqual(1, allEvents.Events.Count, "Should return one event");

        _mockEventRepository.Verify(x => x.UpdateAsync(It.IsAny<Event>(), _cancellationToken), Times.Once);
        _mockEventRepository.Verify(x => x.DeleteAsync(generatedEventId, _cancellationToken), Times.Once);
    }
}
