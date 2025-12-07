using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.Fs.Save;

public abstract class IExclusiveFileSystemBase : IFileSystem
{
	public abstract Result OpenBaseFile(ref UniqueRef<IExclusiveFileBase> outFile, [In][RequiresLocation] ref Path path, OpenMode mode);

	public abstract Result OpenBaseDirectory(ref UniqueRef<IExclusiveDirectoryBase> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode);

	public abstract Result GetFileIdFromPath(out long outId, [In][RequiresLocation] ref Path path, bool isFile);

	public abstract Result CheckSubEntry(out bool isSubEntry, long baseEntryId, long entryIdToCheck, bool isFile);
}
