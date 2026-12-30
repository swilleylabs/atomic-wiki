using Atomic.Core;
using Atomic.Core.Indexing;
using Atomic.Core.IO;
using Atomic.Core.Links;

namespace Atomic.Engine.Lucene.Tests;

/// <summary>The indexing pass shared by `atomic index` and `atomic watch`, on a real corpus and index.</summary>
public sealed class AtomicIndexerTests : IDisposable
{
    private readonly string _container = Path.Combine(Path.GetTempPath(), "atomic-indexer-tests", Guid.NewGuid().ToString("N"));
    private readonly FileSystem _fileSystem = new();
    private readonly AtomicPathFindResult _corpus;
    private readonly AtomicIndexer _sut;
    private readonly LuceneEngine _engine;

    public AtomicIndexerTests()
    {
        var root = Path.Combine(_container, "notes");
        new AtomicInitializer().Initialize(Path.Combine(root, Constants.AtomicDirName));
        _corpus = _fileSystem.FindAtomicRoot(root)!;
        _engine = new LuceneEngine(_fileSystem);
        _sut = new AtomicIndexer(_fileSystem, _engine, new MarkdownParser());
    }

    public void Dispose()
    {
        if (Directory.Exists(_container))
            Directory.Delete(_container, recursive: true);
    }

    [Fact]
    public void Run_ReportsIndexedNotes_SortedWithSlashes()
    {
        Write("b.md", "# B");
        Write(Path.Combine("work", "a.md"), "# A\n\n[[b]]");

        var result = _sut.Run(_corpus, force: false, writeFrontMatter: true);

        Assert.Equal(2, result.NoteCount);
        Assert.Equal(["b.md", "work/a.md"], result.Indexed);
        Assert.Empty(result.Removed);
        Assert.True(result.ChangedAnything);
        Assert.Equal("work/a.md", Assert.Single(result.Graph.Backlinks("b.md")).Source);
        Assert.NotNull(new LinkGraphStore(_fileSystem).Load(_corpus.IndexDir.Path));
    }

    [Fact]
    public void Run_SecondPass_ChangesNothing()
    {
        Write("a.md", "# A");
        _sut.Run(_corpus, force: false, writeFrontMatter: true);

        var result = _sut.Run(_corpus, force: false, writeFrontMatter: true);

        Assert.Empty(result.Indexed);
        Assert.False(result.ChangedAnything);
    }

    [Fact]
    public void Run_WithFrontMatterWriting_AddsItToNotesWithout()
    {
        var path = Write("a.md", "# A");

        _sut.Run(_corpus, force: false, writeFrontMatter: true);

        Assert.StartsWith("---", File.ReadAllText(path));
    }

    [Fact]
    public void Run_WithoutFrontMatterWriting_LeavesNotesUntouched_ButIndexesThem()
    {
        var path = Write("a.md", "# A\n\nActors.");
        var before = File.GetLastWriteTimeUtc(path);

        var result = _sut.Run(_corpus, force: false, writeFrontMatter: false);

        Assert.Equal("# A\n\nActors.", File.ReadAllText(path));
        Assert.Equal(before, File.GetLastWriteTimeUtc(path));
        Assert.Equal(["a.md"], result.Indexed);
        Assert.Equal("a.md", Assert.Single(_engine.Search(new SearchQuery("actors"), _corpus.IndexDir.Path)).Path);
    }

    [Fact]
    public void Run_AfterWatchStylePass_ExplicitIndexAddsFrontMatterAndReindexes()
    {
        var path = Write("a.md", "# A");
        _sut.Run(_corpus, force: false, writeFrontMatter: false);

        var result = _sut.Run(_corpus, force: false, writeFrontMatter: true);

        Assert.StartsWith("---", File.ReadAllText(path));
        Assert.Equal(["a.md"], result.Indexed); // content changed, so it's re-indexed
    }

    [Fact]
    public void Run_ReportsRemovedNotes()
    {
        Write("a.md", "# A");
        var gone = Write("gone.md", "# Gone");
        _sut.Run(_corpus, force: false, writeFrontMatter: true);
        File.Delete(gone);

        var result = _sut.Run(_corpus, force: false, writeFrontMatter: true);

        Assert.Equal(["gone.md"], result.Removed);
        Assert.Empty(result.Indexed);
        Assert.True(result.ChangedAnything);
    }

    [Fact]
    public void Run_Force_ReindexesEverything()
    {
        Write("a.md", "# A");
        Write("b.md", "# B");
        _sut.Run(_corpus, force: false, writeFrontMatter: true);

        var result = _sut.Run(_corpus, force: true, writeFrontMatter: true);

        Assert.Equal(["a.md", "b.md"], result.Indexed);
    }

    private string Write(string relativePath, string markdown)
    {
        var fullPath = Path.Combine(_corpus.Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, markdown);
        return fullPath;
    }
}
