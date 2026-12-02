namespace HackDemoAPI.Tests.Mocks;

using HackDemoAPI.Application.DTO.Events;
using HackDemoAPI.Application.DTO.Requests;
using HackDemoAPI.Application.DTO.Responses;
using HackDemoAPI.Application.Interfaces.IService;
using HackDemoAPI.Application.Interfaces.Services;
using Moq;

/// <summary>
/// Mock builder for IEventService
/// </summary>
public class EventServiceMockBuilder
{
    private readonly Mock<IEventService> _mock;

    public EventServiceMockBuilder()
    {
        _mock = new Mock<IEventService>();
    }

    public Mock<IEventService> Build()
    {
        return _mock;
    }

    public EventServiceMockBuilder WithGetEventById(string eventId, EventDetailsResponse response)
    {
        _mock.Setup(x => x.GetEventByIdAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        return this;
    }       

    public EventServiceMockBuilder WithCreateEvent(CRUDEventRequest request, CRUDEventResponse response)
    {
        _mock.Setup(x => x.CreateAsync(request, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        return this;
    }

    public EventServiceMockBuilder WithGetAllEvents(EventListResponse response)
    {
        _mock.Setup(x => x.GetEventsAsync(It.IsAny<EventSearchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        return this;
    }
}
