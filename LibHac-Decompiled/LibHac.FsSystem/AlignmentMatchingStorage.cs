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
/// <typeparam name="TDataAlignment">The alignment of all accesses made to the base storage.
/// Must be a power of 2 that is less than or equal to 0x200.</typeparam>
/// <typeparam name="TBufferAlignment">The alignment of the destination buffer for the core read. Must be a power of 2.</typeparam>
/// <remarks><para>This class uses a work buffer on the stack to avoid allocations. Because of this the data alignment
/// must be kept small; no larger than 0x200. The <see cref="T:LibHac.FsSystem.AlignmentMatchingStoragePooledBuffer`1" /> class
/// should be used for data alignment sizes larger than this.</para>
/// <para>Based on nnSdk 14.3.0 (FS 14.1.0)</para></remarks>
[SkipLocalsInit]
public class AlignmentMatchingStorage<TDataAlignment, TBufferAlignment> : IStorage where TDataAlignment : struct, IAlignmentMatchingStorageSize where TBufferAlignment : struct, IAlignmentMatchingStorageSize
{
	private IStorage _baseStorage;

	private long _baseStorageSize;

	private bool _isBaseStorageSizeDirty;

	private SharedRef<IStorage> _sharedBaseStorage;

	public static uint DataAlign => TDataAlignment.Alignment;

	public static uint BufferAlign => TBufferAlignment.Alignment;

	public static uint DataAlignMax => 512u;

	private static void VerifyTypeParameters()
	{
		Abort.DoAbortUnless(DataAlign <= DataAlignMax);
		Abort.DoAbortUnless(BitUtil.IsPowerOfTwo<uint>(DataAlign));
		Abort.DoAbortUnless(BitUtil.IsPowerOfTwo<uint>(BufferAlign));
	}

	public AlignmentMatchingStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage)
	{
		VerifyTypeParameters();
		_baseStorage = baseStorage.Get;
		_isBaseStorageSizeDirty = true;
		_sharedBaseStorage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
	}

	public AlignmentMatchingStorage(IStorage baseStorage)
	{
		VerifyTypeParameters();
		_baseStorage = baseStorage;
		_isBaseStorageSizeDirty = true;
	}

	public override void Dispose()
	{
		_sharedBaseStorage.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		global::System.Span<byte> workBuffer = stackalloc byte[(int)DataAlign];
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
		return AlignmentMatchingStorageImpl.Read(_baseStorage, workBuffer, DataAlign, BufferAlign, offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		global::System.Span<byte> workBuffer = stackalloc byte[(int)DataAlign];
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
		return AlignmentMatchingStorageImpl.Write(_baseStorage, workBuffer, DataAlign, BufferAlign, offset, source);
	}

	public override Result Flush()
	{
		return _baseStorage.Flush();
	}

	public override Result SetSize(long size)
	{
		Result result = _baseStorage.SetSize(Alignment.AlignUp<long>(size, (ulong)DataAlign));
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
			_baseStorageSize = size2;
			_isBaseStorageSizeDirty = false;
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
		long num2 = Alignment.AlignDown<long>(offset, (long)DataAlign);
		long size4 = Alignment.AlignUp<long>(offset + num, (ulong)DataAlign) - num2;
		return _baseStorage.OperateRange(outBuffer, operationId, num2, size4, inBuffer);
	}
}
