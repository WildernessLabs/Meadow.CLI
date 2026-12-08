using Meadow.CLI;
using Meadow.Software;
using Xunit;

namespace Meadow.Tooling.Core.Unit.Tests;

/// <summary>
/// These run the real 'dotnet clean' on a small project written to a temporary folder.
/// </summary>
public sealed class BuildManagerCleanTests : IDisposable
{
    private const string CleanError = "the clean step failed on purpose";

    private readonly string _folder = Directory.CreateTempSubdirectory("meadow-clean-").FullName;

    public void Dispose()
    {
        try { Directory.Delete(_folder, true); } catch (IOException) { }
    }

    private string WriteProject(string extra)
    {
        var path = Path.Combine(_folder, "App.csproj");
        File.WriteAllText(path,
            "<Project Sdk=\"Microsoft.NET.Sdk\">" +
            "<PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>" +
            extra +
            "</Project>");
        return path;
    }

    private string WriteProjectThatCannotClean() => WriteProject(
        "<Target Name=\"FailTheClean\" BeforeTargets=\"Clean\">" +
        $"<Error Text=\"{CleanError}\" />" +
        "</Target>");

    [Fact]
    public void AFailedCleanBeforeABuildReportsWhatDotnetSaid()
    {
        var manager = new BuildManager(new FileManager());

        var built = manager.BuildApplication(WriteProjectThatCannotClean());

        Assert.False(built);
        Assert.Contains(manager.BuildErrorText, line => line.Contains("'dotnet clean' failed"));
        Assert.Contains(manager.BuildErrorText, line => line.Contains(": error") && line.Contains(CleanError));
    }

    [Fact]
    public void AFailedCleanBeforeAPublishReportsWhatDotnetSaid()
    {
        var manager = new BuildManager(new FileManager());

        // the clean fails first, so no firmware package is looked for
        var published = manager.PublishApplication(WriteProjectThatCannotClean(), "3.0.0");

        Assert.False(published);
        Assert.Contains(manager.BuildErrorText, line => line.Contains(": error") && line.Contains(CleanError));
    }

    [Fact]
    public void ASuccessfulCleanAndBuildLeaveNoErrorText()
    {
        var manager = new BuildManager(new FileManager());

        var built = manager.BuildApplication(WriteProject(string.Empty));

        Assert.True(built, string.Join(Environment.NewLine, manager.BuildErrorText));
        Assert.Empty(manager.BuildErrorText);
    }
}
