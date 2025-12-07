using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Handles accessing a base <see cref="T:LibHac.Fs.IStorage" /> that must always be accessed via an aligned offset and size. 
/// </summary>
/// <typeparam name="TBufferAlignment">The alignment of the destination buffer for the core read. Must be a power of 2.</typeparam>
/// <remarks><para>This class is basically the same as <see cref="T:LibHac.FsSystem.AlignmentMatchingStoragePooledBuffer`1" /> except
/// it doesn't allocate a work buffer for reads that are already aligned, and it ignores the buffer alignment for reads.</para>
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para></remarks>
public class AlignmentMatchingStorageInBulkRead<TBufferAlignment> : IStorage where TBufferAlignment : struct, IAlignmentMatchingStorageSize
{
	private IStorage _baseStorage;

	private SharedRef<IStorage> _sharedBaseStorage;

	private long _baseStorageSize;

	private uint _dataAlignment;

	public static uint BufferAlign => TBufferAlignment.Alignment;

	public AlignmentMatchingStorageInBulkRead(IStorage baseStorage, int dataAlignment)
	{
		Abort.DoAbortUnless(BitUtil.IsPowerOfTwo<uint>(BufferAlign));
		_baseStorage = baseStorage;
		_baseStorageSize = -1L;
		_dataAlignment = (uint)dataAlignment;
	}

	public AlignmentMatchingStorageInBulkRead([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, int dataAlignment)
	{
		Abort.DoAbortUnless(BitUtil.IsPowerOfTwo<uint>(BufferAlign));
		_baseStorage = baseStorage.Get;
		_baseStorageSize = -1L;
		_dataAlignment = (uint)dataAlignment;
		_sharedBaseStorage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
	}

	public override void Dispose()
	{
		_sharedBaseStorage.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		Result size2 = GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		size2 = IStorage.CheckAccessRange(offset, destination.Length, size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		long num = offset + destination.Length;
		long num2 = Alignment.AlignDown<long>(offset, (long)_dataAlignment);
		long num3 = Alignment.AlignUp<long>(num, (ulong)_dataAlignment) - num2;
		using PooledBuffer pooledBuffer = default(PooledBuffer);
		if (num2 != offset || num3 != destination.Length)
		{
			if (num3 <= PooledBuffer.GetAllocatableSizeMax())
			{
				pooledBuffer.Allocate((int)num3, (int)_dataAlignment);
				if (num3 <= pooledBuffer.GetSize())
				{
					size2 = _baseStorage.Read(num2, pooledBuffer.GetBuffer().Slice(0, (int)num3));
					if (size2.IsFailure())
					{
						return size2.Miss();
					}
					pooledBuffer.GetBuffer().Slice((int)(offset - num2), destination.Length).CopyTo(destination);
					return Result.Success;
				}
				pooledBuffer.Shrink((int)_dataAlignment);
			}
			else
			{
				pooledBuffer.Allocate((int)_dataAlignment, (int)_dataAlignment);
			}
		}
		long num4 = Alignment.AlignUp<long>(offset, (ulong)_dataAlignment);
		long num5 = Alignment.AlignDown<long>(num, (long)_dataAlignment);
		if (offset < num4)
		{
			int num6 = (int)(num4 - offset);
			size2 = _baseStorage.Read(num2, pooledBuffer.GetBuffer().Slice(0, (int)_dataAlignment));
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
			pooledBuffer.GetBuffer().Slice((int)(offset - num2), num6).CopyTo(destination);
		}
		if (num4 < num5)
		{
			int num7 = (int)(num5 - num4);
			global::System.Span<byte> destination2 = destination.Slice((int)(num4 - offset), num7);
			size2 = _baseStorage.Read(num4, destination2);
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
		}
		if (num5 < num)
		{
			int num8 = (int)(num - num5);
			size2 = _baseStorage.Read(num5, pooledBuffer.GetBuffer().Slice(0, (int)_dataAlignment));
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
			pooledBuffer.GetBuffer().Slice(0, num8).CopyTo(destination.Slice((int)(num5 - offset)));
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		Result size2 = GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		size2 = IStorage.CheckAccessRange(offset, source.Length, size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		using PooledBuffer pooledBuffer = new PooledBuffer((int)_dataAlignment, (int)_dataAlignment);
		return AlignmentMatchingStorageImpl.Write(_baseStorage, pooledBuffer.GetBuffer(), _dataAlignment, BufferAlign, offset, source);
	}

	public override Result Flush()
	{
		return _baseStorage.Flush();
	}

	public override Result SetSize(long size)
	{
		Result result = _baseStorage.SetSize(Alignment.AlignUp<long>(size, (ulong)_dataAlignment));
		_baseStorageSize = -1L;
		return result;
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		if (_baseStorageSize < 0)
		{
			long size2;
			Result size3 = _baseStorage.GetSize(out size2);
			if (size3.IsFailure())
			{
				return size3.Miss();
			}
			_baseStorageSize = size2;
		}
		size = _baseStorageSize;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if (operationId == OperationId.InvalidateCache)
		{
			return _baseStorage.OperateRange(OperationId.InvalidateCache, offset, size);
		}
		if (size == 0L)
		{
			return Result.Success;
		}
		Result size3 = GetSize(out var size2);
		if (size3.IsFailure())
		{
			return size3.Miss();
		}
		size3 = IStorage.CheckOffsetAndSize(offset, size);
		if (size3.IsFailure())
		{
			return size3.Miss();
		}
		long num = Math.Min(size, size2 - offset);
		long num2 = Alignment.AlignDown<long>(offset, (long)_dataAlignment);
		long size4 = Alignment.AlignUp<long>(offset + num, (ulong)_dataAlignment) - num2;
		return _baseStorage.OperateRange(outBuffer, operationId, num2, size4, inBuffer);
	}
}
