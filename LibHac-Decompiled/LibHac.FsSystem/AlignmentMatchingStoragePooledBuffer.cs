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
/// <remarks><para>On every access this class allocates a work buffer that is used for handling any partial blocks at
/// the beginning or end of the requested range. For data alignment sizes of 0x200 or smaller
/// <see cref="T:LibHac.FsSystem.AlignmentMatchingStorage`2" /> should be used instead
/// to avoid these allocations.</para>
/// <para>Based on nnSdk 14.3.0 (FS 14.1.0)</para></remarks>
public class AlignmentMatchingStoragePooledBuffer<TBufferAlignment> : IStorage where TBufferAlignment : struct, IAlignmentMatchingStorageSize
{
	private IStorage _baseStorage;

	private long _baseStorageSize;

	private uint _dataAlignment;

	private bool _isBaseStorageSizeDirty;

	private SharedRef<IStorage> _sharedBaseStorage;

	public static uint BufferAlign => TBufferAlignment.Alignment;

	public AlignmentMatchingStoragePooledBuffer(IStorage baseStorage, int dataAlign)
	{
		Abort.DoAbortUnless(BitUtil.IsPowerOfTwo<uint>(BufferAlign));
		_baseStorage = baseStorage;
		_dataAlignment = (uint)dataAlign;
		_isBaseStorageSizeDirty = true;
	}

	public AlignmentMatchingStoragePooledBuffer([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, int dataAlign)
	{
		Abort.DoAbortUnless(BitUtil.IsPowerOfTwo<uint>(BufferAlign));
		_baseStorage = baseStorage.Get;
		_dataAlignment = (uint)dataAlign;
		_isBaseStorageSizeDirty = true;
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
		using PooledBuffer pooledBuffer = default(PooledBuffer);
		pooledBuffer.AllocateParticularlyLarge((int)_dataAlignment, (int)_dataAlignment);
		return AlignmentMatchingStorageImpl.Read(_baseStorage, pooledBuffer.GetBuffer(), _dataAlignment, BufferAlign, offset, destination);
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
		using PooledBuffer pooledBuffer = default(PooledBuffer);
		pooledBuffer.AllocateParticularlyLarge((int)_dataAlignment, (int)_dataAlignment);
		return AlignmentMatchingStorageImpl.Write(_baseStorage, pooledBuffer.GetBuffer(), _dataAlignment, BufferAlign, offset, source);
	}

	public override Result Flush()
	{
		return _baseStorage.Flush();
	}

	public override Result SetSize(long size)
	{
		Result result = _baseStorage.SetSize(Alignment.AlignUp<long>(size, (ulong)_dataAlignment));
		_isBaseStorageSizeDirty = true;
		return result;
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		if (_isBaseStorageSizeDirty)
		{
			long size2;
			Result size3 = _baseStorage.GetSize(out size2);
			if (size3.IsFailure())
			{
				return size3.Miss();
			}
			_isBaseStorageSizeDirty = false;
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
