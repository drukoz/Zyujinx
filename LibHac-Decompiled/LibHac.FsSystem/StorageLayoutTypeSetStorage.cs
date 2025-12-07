using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.IStorage" />, automatically setting the thread's storage type when accessing the storage.
/// This is used to determine which storage speed emulation parameters to use for the current thread.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class StorageLayoutTypeSetStorage : IStorage
{
	private SharedRef<IStorage> _baseStorage;

	private StorageLayoutType _storageFlag;

	public StorageLayoutTypeSetStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, StorageLayoutType storageFlag)
	{
		_baseStorage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
		_storageFlag = storageFlag;
	}

	public override void Dispose()
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			_baseStorage.Destroy();
		}
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseStorage.Get.Read(offset, destination);
		}
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseStorage.Get.Write(offset, source);
		}
	}

	public override Result Flush()
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseStorage.Get.Flush();
		}
	}

	public override Result SetSize(long size)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseStorage.Get.SetSize(size);
		}
	}

	public override Result GetSize(out long size)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseStorage.Get.GetSize(out size);
		}
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
		}
	}
}
