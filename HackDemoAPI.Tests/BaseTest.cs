namespace HackDemoAPI.Tests;

/// <summary>
/// Base test class providing common setup and utilities for all tests
/// </summary>
public abstract class BaseTest
{
    /// <summary>
    /// Gets the test name from the xUnit test context
    /// </summary>
    protected string TestName { get; set; } = string.Empty;

    /// <summary>
    /// Setup method that can be overridden in derived test classes
    /// </summary>
    protected virtual void Setup()
    {
        // Override in derived classes if needed
    }

    /// <summary>
    /// Teardown method that can be overridden in derived test classes
    /// </summary>
    protected virtual void Teardown()
    {
        // Override in derived classes if needed
    }
}
