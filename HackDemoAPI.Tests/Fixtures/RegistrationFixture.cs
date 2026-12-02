namespace HackDemoAPI.Tests.Fixtures;

using Bogus;
using HackDemoAPI.Domain.Entities;

/// <summary>
/// Test fixture for generating fake Registration data
/// </summary>
public class RegistrationFixture
{
    private readonly Faker<Registration> _registrationFaker;

    public RegistrationFixture()
    {
        _registrationFaker = new Faker<Registration>()
            .RuleFor(r => r.RegistrationId, f => f.Random.Guid().ToString())
            .RuleFor(r => r.EventId, f => f.Random.Guid().ToString())
            .RuleFor(r => r.CreatedBy, f => f.Random.Guid().ToString())
            .RuleFor(r => r.CreatedOn, f => f.Date.Recent())
            .RuleFor(r => r.Status, f => f.PickRandom(new[] { "1", "2", "3" }));
    }

    /// <summary>
    /// Generates a single fake Registration
    /// </summary>
    public Registration GenerateRegistration()
    {
        return _registrationFaker.Generate();
    }

    /// <summary>
    /// Generates multiple fake Registrations
    /// </summary>
    public List<Registration> GenerateRegistrations(int count)
    {
        return _registrationFaker.Generate(count);
    }

    /// <summary>
    /// Generates a Registration with specific properties
    /// </summary>
    public Registration GenerateRegistrationForEventAndUser(string eventId, string userId)
    {
        return _registrationFaker
            .RuleFor(r => r.EventId, eventId)
            .RuleFor(r => r.CreatedBy, userId)
            .Generate();
    }
}
