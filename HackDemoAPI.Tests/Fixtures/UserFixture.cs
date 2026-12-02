namespace HackDemoAPI.Tests.Fixtures;

using Bogus;
using HackDemoAPI.Domain.Entities;

/// <summary>
/// Test fixture for generating fake User data
/// </summary>
public class UserFixture
{
    private readonly Faker<User> _userFaker;

    public UserFixture()
    {
        _userFaker = new Faker<User>()
            .RuleFor(u => u.Id, f => f.Random.Guid())
            .RuleFor(u => u.FirstName, f => f.Person.FirstName)
            .RuleFor(u => u.LastName, f => f.Person.LastName)
            .RuleFor(u => u.Email, f => f.Internet.Email())
            .RuleFor(u => u.PasswordHash, f => f.Internet.Password(8))
            .RuleFor(u => u.Role, f => f.PickRandom("User", "Admin"))
            .RuleFor(u => u.CreatedOnUtc, f => f.Date.Past())
            .RuleFor(u => u.RefreshToken, f => f.Random.AlphaNumeric(32))
            .RuleFor(u => u.RefreshTokenExpiry, f => f.Date.Future());
    }

    /// <summary>
    /// Generates a single fake User
    /// </summary>
    public User GenerateUser()
    {
        return _userFaker.Generate();
    }

    /// <summary>
    /// Generates multiple fake Users
    /// </summary>
    public List<User> GenerateUsers(int count)
    {
        return _userFaker.Generate(count);
    }

    /// <summary>
    /// Generates a User with specific properties
    /// </summary>
    public User GenerateUserWithEmail(string email)
    {
        return _userFaker
            .RuleFor(u => u.Email, email)
            .Generate();
    }
}
