using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Diag;

namespace LibHac.Fs;

/// <summary>
/// Allows interacting with a <see cref="T:System.Byte" /> array via the <see cref="T:LibHac.Fs.IStorage" /> interface.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class MemoryStorage : IStorage
{
	private byte[] _buffer;

	private int _size;

	public MemoryStorage(byte[] buffer)
	{
		_buffer = buffer;
		_size = buffer.Length;
	}

	public MemoryStorage(byte[] buffer, int size)
	{
		Abort.DoAbortUnless(buffer == null || (0 <= size && size < buffer.Length));
		_buffer = buffer;
		_size = size;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		Result result = IStorage.CheckAccessRange(offset, destination.Length, _size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		MemoryExtensions.AsSpan<byte>(_buffer, (int)offset, destination.Length).CopyTo(destination);
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		Result result = IStorage.CheckAccessRange(offset, source.Length, _size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		source.CopyTo(MemoryExtensions.AsSpan<byte>(_buffer, (int)offset));
		return Result.Success;
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForMemoryStorage.Log();
	}

	public override Result GetSize(out long size)
	{
		size = _size;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
			return Result.Success;
		case OperationId.QueryRange:
			if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
			{
				return ResultFs.InvalidSize.Log();
			}
			global::System.Runtime.CompilerServices.Unsafe.As<byte, QueryRangeInfo>(ref MemoryMarshal.GetReference<byte>(outBuffer)).Clear();
			return Result.Success;
		default:
			return ResultFs.UnsupportedOperateRangeForMemoryStorage.Log();
		}
	}
}
