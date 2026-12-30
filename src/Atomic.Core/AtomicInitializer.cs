namespace Atomic.Core;

public interface IAtomicInitializer
{
    bool IsInitialized(string atomicDirectory);
    void Initialize(string atomicDirectory);
}

public class AtomicInitializer : IAtomicInitializer
{
    public bool IsInitialized(string atomicDirectory)
    {
        return Directory.Exists(atomicDirectory);
    }

    public void Initialize(string atomicDirectory)
    {
        var indexDir = Path.Combine(atomicDirectory, Constants.IndexDirName);
        var cacheDir = Path.Combine(atomicDirectory, Constants.CacheDirName);
        
        Directory.CreateDirectory(atomicDirectory);
        Directory.CreateDirectory(indexDir);
        Directory.CreateDirectory(cacheDir);
    }
}