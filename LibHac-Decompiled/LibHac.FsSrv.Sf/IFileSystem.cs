using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface IFileSystem : global::System.IDisposable
{
	Result GetImpl(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem);

	Result CreateFile([In][RequiresLocation] ref Path path, long size, int option);

	Result DeleteFile([In][RequiresLocation] ref Path path);

	Result CreateDirectory([In][RequiresLocation] ref Path path);

	Result DeleteDirectory([In][RequiresLocation] ref Path path);

	Result DeleteDirectoryRecursively([In][RequiresLocation] ref Path path);

	Result RenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath);

	Result RenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath);

	Result GetEntryType(out uint entryType, [In][RequiresLocation] ref Path path);

	Result OpenFile(ref SharedRef<IFile> outFile, [In][RequiresLocation] ref Path path, uint mode);

	Result OpenDirectory(ref SharedRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, uint mode);

	Result Commit();

	Result GetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path);

	Result GetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path);

	Result CleanDirectoryRecursively([In][RequiresLocation] ref Path path);

	Result GetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path);

	Result QueryEntry(OutBuffer outBuffer, InBuffer inBuffer, int queryId, [In][RequiresLocation] ref Path path);

	Result GetFileSystemAttribute(out FileSystemAttribute outAttribute);
}
