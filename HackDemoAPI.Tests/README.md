# HackDemoAPI Test Project

Comprehensive test project for HackDemoAPI with clean architecture folder structure.

## Project Structure

```
HackDemoAPI.Tests/
??? Unit/                           # Unit Tests (isolated component tests)
?   ??? Services/                   # Service layer tests
?   ?   ??? EventServiceTests.cs
?   ?   ??? AuthServiceTests.cs
?   ?   ??? RegistrationServiceTests.cs
?   ?   ??? SeatServiceTests.cs
?   ??? Controllers/                # Controller layer tests
?       ??? EventsControllerTests.cs
?       ??? AuthControllerTests.cs
?       ??? RegistrationsControllerTests.cs
??? Integration/                    # Integration Tests (end-to-end workflows)
?   ??? EventManagementWorkflowTests.cs
?   ??? RegistrationWorkflowTests.cs
?   ??? AuthenticationWorkflowTests.cs
??? Fixtures/                       # Test Data Fixtures (Bogus data generators)
?   ??? EventFixture.cs
?   ??? UserFixture.cs
?   ??? RegistrationFixture.cs
??? Mocks/                          # Mock Builders (fluent mock setup)
?   ??? EventServiceMockBuilder.cs
?   ??? AuthServiceMockBuilder.cs
?   ??? RegistrationServiceMockBuilder.cs
??? BaseTest.cs                     # Base class for all tests
??? SharedTestCollection.cs         # Shared fixture collection
??? GlobalUsings.cs                 # Global namespace imports
??? HackDemoAPI.Tests.csproj       # Test project file

```

## Testing Stack

- **Framework**: xUnit
- **Mocking**: Moq
- **Assertions**: FluentAssertions
- **Fake Data**: Bogus
- **Test SDK**: Microsoft.NET.Test.Sdk

## Getting Started

### Running Tests

```bash
# Run all tests
dotnet test

# Run specific test project
dotnet test HackDemoAPI.Tests.csproj

# Run with verbosity
dotnet test --verbosity detailed

# Run specific test category
dotnet test --filter "Category=Unit"
```

### Writing Tests

#### Unit Tests
Unit tests focus on individual components in isolation:

```csharp
public class EventServiceTests
{
    private readonly Mock<IEventRepository> _mockEventRepository;
    private readonly IEventService _eventService;

    public EventServiceTests()
    {
        _mockEventRepository = new Mock<IEventRepository>();
        _eventService = new EventService(_mockEventRepository.Object);
    }

    [Fact]
    public async Task GetEventById_WithValidId_ReturnsEvent()
    {
        // Arrange
        var eventId = "test-id";
        var expectedEvent = new EventFixture().GenerateEvent();

        _mockEventRepository
            .Setup(x => x.GetEventByIdAsync(eventId))
            .ReturnsAsync(expectedEvent);

        // Act
        var result = await _eventService.GetEventById(eventId);

        // Assert
        result.Should().NotBeNull();
        _mockEventRepository.Verify(x => x.GetEventByIdAsync(eventId), Times.Once);
    }
}
```

#### Integration Tests
Integration tests verify complete workflows:

```csharp
[Fact]
public async Task EventRegistrationWorkflow_ShouldSucceed()
{
    // Arrange - Setup complete workflow

    // Act - Execute workflow

    // Assert - Verify complete results
}
```

#### Using Test Fixtures
Fixtures provide consistent test data:

```csharp
var eventFixture = new EventFixture();
var testEvent = eventFixture.GenerateEvent();
var multipleEvents = eventFixture.GenerateEvents(5);
```

#### Using Mock Builders
Fluent builders simplify mock setup:

```csharp
var mockAuthService = new AuthServiceMockBuilder()
    .WithLogin(loginRequest, loginResponse)
    .WithRegisterUser(registerRequest, authResponse)
    .Build();
```

## Best Practices

1. **Test Naming**: Follow the pattern `MethodName_Scenario_ExpectedResult`
2. **AAA Pattern**: Arrange-Act-Assert for clear test structure
3. **One Assert Per Test**: Keep tests focused on a single behavior
4. **DRY Principle**: Use fixtures and builders to avoid duplication
5. **Mocking**: Mock external dependencies, test the class in isolation
6. **Coverage**: Aim for high code coverage, focus on critical paths

## Adding New Tests

1. Create a new test class in the appropriate folder
2. Inherit from `BaseTest` or `ICollectionFixture<>`
3. Use fixtures for test data
4. Use mock builders for service mocks
5. Follow the AAA pattern
6. Use FluentAssertions for readable assertions

## CI/CD Integration

These tests are ready for CI/CD pipelines. Example for Azure DevOps:

```yaml
- task: DotNetCoreCLI@2
  inputs:
    command: 'test'
    projects: '**/HackDemoAPI.Tests.csproj'
    arguments: '--configuration Release --no-build'
```

## Contributing

When adding new features to HackDemoAPI:
1. Write tests first (TDD approach recommended)
2. Implement the feature
3. Ensure all tests pass
4. Maintain or improve code coverage
