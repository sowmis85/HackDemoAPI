using HackDemoAPI.Domain.Entities;
using Bogus;

namespace HackDemoAPI.Tests.Fixtures;
/// <summary>
/// Test fixture for generating fake Event data
/// </summary>
public class EventFixture
{
    private readonly Faker<Event> _eventFaker;

    public EventFixture()
    {
        _eventFaker = new Faker<Event>()
            .RuleFor(e => e.EventId, f => f.Random.Guid().ToString())
            .RuleFor(e => e.Title, f => f.Company.CatchPhrase())
            .RuleFor(e => e.Description, f => f.Lorem.Paragraph())
            .RuleFor(e => e.StartDate, f => f.Date.Future())
            .RuleFor(e => e.Location, f => f.Address.City())          
            .RuleFor(e => e.Category, f => f.PickRandom(new[] { "Workshop", "Conference", "Training" }))
            .RuleFor(e => e.Status, f => f.PickRandom(new[] { "Waitlisted", "Confirmed", "Cancelled" }))
            .RuleFor(e => e.Capacity, f => f.Random.Int(1, 1000));
    }

    /// <summary>
    /// Generates a single fake Event
    /// </summary>
    public Event GenerateEvent()
    {
        return _eventFaker.Generate();
    }

    /// <summary>
    /// Generates multiple fake Events
    /// </summary>
    public List<Event> GenerateEvents(int count)
    {
        return _eventFaker.Generate(count);
    }

    /// <summary>
    /// Generates an Event with specific properties
    /// </summary>
    public Event GenerateEventWithProperties(string eventName, int seats)
    {
        return _eventFaker
            .RuleFor(e => e.Title, eventName)
            .RuleFor(e => e.Capacity, seats)
            .Generate();
    }
}
