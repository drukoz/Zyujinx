using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Mem;

namespace LibHac.FsSystem;

/// <summary>
/// Allocates a buffer from the provided <see cref="T:LibHac.MemoryResource" /> that is deallocated
/// when the <see cref="T:LibHac.FsSystem.MemoryResourceBufferHoldStorage" /> is disposed.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class MemoryResourceBufferHoldStorage : IStorage
{
	private SharedRef<IStorage> _storage;

	private MemoryResource _memoryResource;

	private Buffer _buffer;

	public MemoryResourceBufferHoldStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, MemoryResource memoryResource, int bufferSize)
	{
		_storage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
		_memoryResource = memoryResource;
		_buffer = memoryResource.Allocate(bufferSize);
	}

	public override void Dispose()
	{
		if (!_buffer.IsNull)
		{
			_memoryResource.Deallocate(ref _buffer);
		}
		_storage.Destroy();
		base.Dispose();
	}

	public bool IsValid()
	{
		return !_buffer.IsNull;
	}

	public Buffer GetBuffer()
	{
		return _buffer;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return _storage.Get.Read(offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return _storage.Get.Write(offset, source);
	}

	public override Result Flush()
	{
		return _storage.Get.Flush();
	}

	public override Result SetSize(long size)
	{
		return _storage.Get.SetSize(size);
	}

	public override Result GetSize(out long size)
	{
		return _storage.Get.GetSize(out size);
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return _storage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
	}
}
