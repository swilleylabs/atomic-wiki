using Atomic.Cli.Commands;
using Atomic.Core.IO;
using NSubstitute;

namespace Atomic.Cli.Tests;

public class McpCommandTests
{
    [Theory]
    [InlineData("mcp")]
    [InlineData("MCP")]
    public void Use_ReturnsTrue_ForMcpCommand(string command)
    {
        Assert.True(new McpCommand(Substitute.For<IFileSystem>(), TextWriter.Null).Use(command));
    }

    [Theory]
    [InlineData("mcp", "--bogus")]
    [InlineData("mcp", "--root")]
    [InlineData("mcp", "--root", "a", "--root", "b")]
    [InlineData("mcp", "extra")]
    public void Execute_BadArguments_PrintsUsageToStderr(params string[] args)
    {
        var error = new StringWriter();
        var fileSystem = Substitute.For<IFileSystem>();

        var result = new McpCommand(fileSystem, error).Execute(args);

        Assert.Equal(2, result);
        Assert.Contains("Usage: atomic mcp", error.ToString());
        fileSystem.DidNotReceive().FindAtomicRoot(Arg.Any<string>());
    }

    [Fact]
    public void Execute_RootFolderMissing_ReturnsTwo()
    {
        var error = new StringWriter();
        var fileSystem = Substitute.For<IFileSystem>();
        fileSystem.DirectoryExists(Arg.Any<string>()).Returns(false);

        var result = new McpCommand(fileSystem, error).Execute(["mcp", "--root", "/no/such/folder"]);

        Assert.Equal(2, result);
        Assert.Contains("folder not found", error.ToString());
    }

    [Fact]
    public void Execute_NoCorpus_ReturnsThreeWithoutStartingServer()
    {
        var error = new StringWriter();
        var fileSystem = Substitute.For<IFileSystem>();
        fileSystem.GetCurrentDirectory().Returns("/somewhere");
        fileSystem.FindAtomicRoot("/somewhere").Returns((AtomicPathFindResult?)null);

        var result = new McpCommand(fileSystem, error).Execute(["mcp"]);

        Assert.Equal(3, result);
        Assert.Contains("no .atomic directory found from /somewhere", error.ToString());
    }

    [Fact]
    public void Execute_Root_ExpandsHomeDirectory()
    {
        var error = new StringWriter();
        var fileSystem = Substitute.For<IFileSystem>();
        fileSystem.DirectoryExists(Arg.Any<string>()).Returns(true);
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        new McpCommand(fileSystem, error).Execute(["mcp", "--root", "~/notes"]);

        fileSystem.Received(1).FindAtomicRoot(Path.Combine(home, "notes"));
    }
}
