using System;
using LibHac.Mem;

namespace LibHac.Kvdb;

internal struct AutoBuffer : global::System.IDisposable
{
	private const int Alignment = 16;

	private MemoryResource _memoryResource;

	private Buffer _buffer;

	public global::System.Span<byte> Get()
	{
		return _buffer.Span;
	}

	public int GetSize()
	{
		return _buffer.Length;
	}

	public Result Initialize(long size, MemoryResource memoryResource)
	{
		Buffer buffer = memoryResource.Allocate(size, 16);
		if (buffer.IsNull)
		{
			return ResultKvdb.AllocationFailed.Log();
		}
		_memoryResource = memoryResource;
		_buffer = buffer;
		return Result.Success;
	}

	public void Dispose()
	{
		if (!_buffer.IsNull)
		{
			_memoryResource.Deallocate(ref _buffer, 16);
		}
	}
}
