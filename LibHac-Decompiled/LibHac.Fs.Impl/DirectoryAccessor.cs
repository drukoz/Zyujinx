using System;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.Fs.Impl;

/// <summary>
/// Provides access to a directory in a mounted file system and handles closing the directory.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class DirectoryAccessor : global::System.IDisposable
{
	private UniqueRef<IDirectory> _directory;

	private FileSystemAccessor _parentFileSystem;

	public DirectoryAccessor(ref UniqueRef<IDirectory> directory, FileSystemAccessor parentFileSystem)
	{
		_directory = new UniqueRef<IDirectory>(ref directory);
		_parentFileSystem = parentFileSystem;
	}

	public void Dispose()
	{
		_directory.Reset();
		_parentFileSystem.NotifyCloseDirectory(this);
		_directory.Destroy();
	}

	public FileSystemAccessor GetParent()
	{
		return _parentFileSystem;
	}

	public Result Read(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		return _directory.Get.Read(out entriesRead, entryBuffer);
	}

	public Result GetEntryCount(out long entryCount)
	{
		return _directory.Get.GetEntryCount(out entryCount);
	}
}
