using TlsSimulation.Scenarios;
using TlsSimulation.Tests.Infrastructure;

namespace TlsSimulation.Tests.Scenarios;

public sealed class ScenarioCatalogTests
{
    private static readonly string[] Nodes = ["A", "B", "C", "D", "E", "F"];
    private static readonly string[] Links = ["A-B", "B-C", "C-D", "D-E", "B-F", "F-E"];

    [Theory]
    [InlineData("handshake")]
    [InlineData("mesh")]
    [InlineData("file")]
    [InlineData("broadcast")]
    [InlineData("impostor")]
    [InlineData("tamper")]
    public async Task Find_WhenScenarioIsRegistered_ReturnsScenarioThatCompletes(string name)
    {
        // Arrange
        using var testEnvironment = await TestEnvironment.CreateAsync(Nodes, Links, TestContext.Current.CancellationToken);

        var sut = ScenarioCatalog.Find(name);
        Assert.NotNull(sut);

        // Act
        var actual = await Record.ExceptionAsync(
            () => sut.RunAsync(testEnvironment.Environment, TestContext.Current.CancellationToken));

        // Assert
        Assert.Null(actual);
    }
}
