using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IDirectory" />, automatically setting the thread's storage type when accessing the directory.
/// This is used to determine which storage speed emulation parameters to use for the current thread.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class StorageLayoutTypeSetDirectory : IDirectory
{
	private UniqueRef<IDirectory> _baseDirectory;

	private StorageLayoutType _storageFlag;

	public StorageLayoutTypeSetDirectory(ref UniqueRef<IDirectory> baseDirectory, StorageLayoutType storageFlag)
	{
		_baseDirectory = new UniqueRef<IDirectory>(ref baseDirectory);
		_storageFlag = storageFlag;
	}

	public override void Dispose()
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			_baseDirectory.Destroy();
		}
		base.Dispose();
	}

	protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseDirectory.Get.Read(out entriesRead, entryBuffer);
		}
	}

	protected override Result DoGetEntryCount(out long entryCount)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseDirectory.Get.GetEntryCount(out entryCount);
		}
	}
}
