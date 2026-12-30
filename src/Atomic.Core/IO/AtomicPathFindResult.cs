namespace Atomic.Core.IO;

public class AtomicPathFindResult
{
    public required string Root { get; init; }
    public required AtomicDirectory AtomicDir { get; init; }
    public required AtomicDirectory IndexDir { get; init; }
    public required AtomicDirectory CacheDir { get; init; }
}

public class AtomicDirectory
{
    public required bool Exists { get; init; }
    public required string Path { get; init; }
}
