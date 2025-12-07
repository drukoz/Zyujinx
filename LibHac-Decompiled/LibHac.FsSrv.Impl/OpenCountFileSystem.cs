using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;

namespace LibHac.FsSrv.Impl;

internal class OpenCountFileSystem : ForwardingFileSystem
{
	private SharedRef<IEntryOpenCountSemaphoreManager> _entryCountSemaphore;

	private UniqueRef<IUniqueLock> _mountCountSemaphore;

	public OpenCountFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref SharedRef<IEntryOpenCountSemaphoreManager> entryCountSemaphore)
		: base(ref baseFileSystem)
	{
		_entryCountSemaphore = SharedRef<IEntryOpenCountSemaphoreManager>.CreateCopy(ref entryCountSemaphore);
	}

	public OpenCountFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref SharedRef<IEntryOpenCountSemaphoreManager> entryCountSemaphore, ref UniqueRef<IUniqueLock> mountCountSemaphore)
		: base(ref baseFileSystem)
	{
		_entryCountSemaphore = SharedRef<IEntryOpenCountSemaphoreManager>.CreateCopy(ref entryCountSemaphore);
		_mountCountSemaphore = new UniqueRef<IUniqueLock>(ref mountCountSemaphore);
	}

	public static SharedRef<IFileSystem> CreateShared([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref SharedRef<IEntryOpenCountSemaphoreManager> entryCountSemaphore, ref UniqueRef<IUniqueLock> mountCountSemaphore)
	{
		return new SharedRef<IFileSystem>(new OpenCountFileSystem(ref baseFileSystem, ref entryCountSemaphore, ref mountCountSemaphore));
	}

	public static SharedRef<IFileSystem> CreateShared([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref SharedRef<IEntryOpenCountSemaphoreManager> entryCountSemaphore)
	{
		return new SharedRef<IFileSystem>(new OpenCountFileSystem(ref baseFileSystem, ref entryCountSemaphore));
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		return base.DoOpenFile(ref outFile, ref path, mode);
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		return base.DoOpenDirectory(ref outDirectory, ref path, mode);
	}

	public override void Dispose()
	{
		_entryCountSemaphore.Destroy();
		_mountCountSemaphore.Destroy();
		base.Dispose();
	}
}
