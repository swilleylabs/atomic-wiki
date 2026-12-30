using Atomic.Core.IO;

namespace Atomic.Core.Tests;

public sealed class AtomicConfigTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"atomic-config-{Guid.NewGuid():N}.toml");

    public void Dispose() => File.Delete(_path);

    [Theory]
    [InlineData("default_editor = \"code\"\n", "code")]
    [InlineData("# Atomic configuration\n\n  default_editor=nvim  \n", "nvim")]
    [InlineData("default_editor = \"/Applications/My Editor.app/editor\"\n", "/Applications/My Editor.app/editor")]
    [InlineData("# default_editor = \"code\"\n", null)]
    [InlineData("default_editor = \"\"\n", null)]
    [InlineData("other = \"x\"\n", null)]
    public void ReadDefaultEditor(string toml, string? expected)
    {
        File.WriteAllText(_path, toml);

        Assert.Equal(expected, AtomicConfig.ReadDefaultEditor(new FileSystem(), _path));
    }

    [Fact]
    public void ReadDefaultEditor_MissingFile_IsNull()
    {
        Assert.Null(AtomicConfig.ReadDefaultEditor(new FileSystem(), _path));
    }
}
