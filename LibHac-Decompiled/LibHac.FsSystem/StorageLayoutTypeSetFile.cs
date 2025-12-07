using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IFile" />, automatically setting the thread's storage type when accessing the file.
/// This is used to determine which storage speed emulation parameters to use for the current thread.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class StorageLayoutTypeSetFile : IFile
{
	private IFile _baseFile;

	private UniqueRef<IFile> _baseFileUnique;

	private SharedRef<IFile> _baseFileShared;

	private StorageLayoutType _storageFlag;

	public StorageLayoutTypeSetFile(ref UniqueRef<IFile> baseFile, StorageLayoutType storageFlag)
	{
		_baseFile = baseFile.Get;
		_baseFileUnique = new UniqueRef<IFile>(ref baseFile);
		_storageFlag = storageFlag;
	}

	public StorageLayoutTypeSetFile([In][RequiresLocation] ref SharedRef<IFile> baseFile, StorageLayoutType storageFlag)
	{
		_baseFile = baseFile.Get;
		_baseFileShared = SharedRef<IFile>.CreateCopy(ref baseFile);
		_storageFlag = storageFlag;
	}

	public override void Dispose()
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			_baseFile = null;
			_baseFileUnique.Destroy();
			_baseFileShared.Destroy();
		}
		base.Dispose();
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFile.Read(out bytesRead, offset, destination, in option);
		}
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFile.Write(offset, source, in option);
		}
	}

	protected override Result DoFlush()
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFile.Flush();
		}
	}

	protected override Result DoSetSize(long size)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFile.SetSize(size);
		}
	}

	protected override Result DoGetSize(out long size)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFile.GetSize(out size);
		}
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFile.OperateRange(outBuffer, operationId, offset, size, inBuffer);
		}
	}
}
