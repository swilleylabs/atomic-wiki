namespace Atomic.Core.Tests;

public class AtomicDocumentContentTests
{
    private static AtomicDocumentContent Content(string markdown) => new(markdown, new MarkdownParser());

    // Without a recursion limit in the YAML parser this overflows the stack, which can't be
    // caught and would let one note kill the process (`atomic watch`, the MCP server).
    [Fact]
    public void DeeplyNestedFrontMatter_ThrowsInsteadOfOverflowingTheStack()
    {
        const int depth = 20_000;
        var nested = new string('[', depth) + new string(']', depth);

        Assert.ThrowsAny<YamlDotNet.Core.YamlException>(() => Content($"---\nextra:\n  k: {nested}\n---\n# Note"));
    }

    [Fact]
    public void ToSearchContent_RemovesTitleHeading_ButKeepsTitleWordsInBody()
    {
        var content = Content("# Orleans\n\nOrleans streams deliver events. Use Orleans for actors.");

        var text = content.ToSearchContent();

        Assert.DoesNotContain("<h1", text);
        Assert.Contains("Orleans streams deliver events.", text);
        Assert.Contains("Use Orleans for actors.", text);
        Assert.Equal("Orleans", content.GetTitle());
    }

    [Fact]
    public void ToSearchContent_OnlyFirstH1IsTheTitle()
    {
        var text = Content("# One\n\nBody\n\n# Two\n\nMore").ToSearchContent();

        Assert.DoesNotContain("One", text);
        Assert.Contains("Two", text);
    }

    [Fact]
    public void GetHeadings_SkipsTitleAndCodeBlocks()
    {
        var content = Content(
            "---\ntags: []\n---\n# Title\n\n## First `code` part\n\n```md\n## Not a heading\n```\n\n### Second\n\n#### \n");

        Assert.Equal(["First code part", "Second"], content.GetHeadings());
    }

    [Fact]
    public void GetHeadings_EmptyBody()
    {
        Assert.Empty(Content("").GetHeadings());
    }
}
