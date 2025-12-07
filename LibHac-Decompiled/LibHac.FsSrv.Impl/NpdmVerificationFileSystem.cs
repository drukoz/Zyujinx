using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Wraps a code <see cref="T:LibHac.Fs.Fsa.IFileSystem" />. Contains the hash of the code filesystem's .npdm file. When opening the npdm
/// file, a <see cref="T:LibHac.FsSrv.Impl.NpdmVerificationFile" /> is used to ensure that the npdm file hasn't been modified.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class NpdmVerificationFileSystem : IFileSystem
{
	private readonly NpdmHash _hash;

	private readonly ReadOnlyFileSystem _baseFileSystem;

	private static global::System.ReadOnlySpan<byte> NpdmFilePath => (global::System.ReadOnlySpan<byte>)new byte[10] { 47, 109, 97, 105, 110, 46, 110, 112, 100, 109 };

	public NpdmVerificationFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, NpdmHash hash)
	{
		_hash = hash;
		_baseFileSystem = new ReadOnlyFileSystem(ref baseFileSystem);
	}

	public override void Dispose()
	{
		_baseFileSystem?.Dispose();
		base.Dispose();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		Result result = _baseFileSystem.OpenFile(ref uniqueRef.Ref, ref path, mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (path != NpdmFilePath)
		{
			outFile.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		using UniqueRef<IFile> uniqueRef2 = new UniqueRef<IFile>(new NpdmVerificationFile(ref uniqueRef.Ref, _hash));
		outFile.Set(ref uniqueRef2.Ref);
		return Result.Success;
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		return _baseFileSystem.CreateFile(ref path, size, option).Ret();
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.DeleteFile(ref path).Ret();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.CreateDirectory(ref path).Ret();
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.DeleteDirectory(ref path).Ret();
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.DeleteDirectoryRecursively(ref path).Ret();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.CleanDirectoryRecursively(ref path).Ret();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return _baseFileSystem.RenameFile(ref currentPath, ref newPath).Ret();
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return _baseFileSystem.RenameDirectory(ref currentPath, ref newPath).Ret();
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.GetEntryType(out entryType, ref path).Ret();
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.GetFreeSpaceSize(out freeSpace, ref path).Ret();
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.GetFreeSpaceSize(out totalSpace, ref path).Ret();
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		return _baseFileSystem.OpenDirectory(ref outDirectory, ref path, mode).Ret();
	}

	protected override Result DoCommit()
	{
		return _baseFileSystem.Commit().Ret();
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		return _baseFileSystem.CommitProvisionally(counter).Ret();
	}

	protected override Result DoRollback()
	{
		return _baseFileSystem.Rollback().Ret();
	}

	protected override Result DoFlush()
	{
		return _baseFileSystem.Flush().Ret();
	}

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.GetFileTimeStampRaw(out timeStamp, ref path).Ret();
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.QueryEntry(outBuffer, inBuffer, queryId, ref path).Ret();
	}
}
