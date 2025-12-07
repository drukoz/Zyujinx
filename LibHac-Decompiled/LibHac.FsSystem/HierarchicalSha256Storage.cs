using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Read and writes the storages generally used by code filesystems in NCAs. These use a Merkle tree to verify the
/// integrity of the data.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class HierarchicalSha256Storage : IStorage
{
	[InlineArray(3)]
	[NonCopyableDisposable]
	public struct BaseStorages : global::System.IDisposable
	{
		private ValueSubStorage _0;

		public void Dispose()
		{
			for (int i = 0; i < 3; i++)
			{
				_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<BaseStorages, ValueSubStorage>(ref this, 3)[i].Dispose();
			}
		}
	}

	private const int LayerCount = 3;

	private const int HashSize = 32;

	private ValueSubStorage _baseStorage;

	private long _baseStorageSize;

	private global::System.Memory<byte> _hashBuffer;

	private int _hashTargetBlockSize;

	private int _log2SizeRatio;

	private IHash256GeneratorFactory _hashGeneratorFactory;

	private SdkMutexType _mutex;

	public HierarchicalSha256Storage()
	{
		_baseStorage = new ValueSubStorage();
		_mutex = new SdkMutexType();
	}

	public override void Dispose()
	{
		_baseStorage.Dispose();
		base.Dispose();
	}

	public Result Initialize([In][RequiresLocation] ref BaseStorages baseStorages, int layerCount, uint hashTargetBlockSize, global::System.Memory<byte> hashBuffer, IHash256GeneratorFactory hashGeneratorFactory)
	{
		_hashTargetBlockSize = (int)hashTargetBlockSize;
		_log2SizeRatio = _003CHierarchicalSha256Storage_003EF8F666B09F5C5972145CD7E6346AA067579D0F35E653DE9016384098CACAE6BEB__Anonymous.Log2((int)(hashTargetBlockSize / 32u));
		_hashGeneratorFactory = hashGeneratorFactory;
		Result size = _003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<BaseStorages, ValueSubStorage>(in baseStorages, 2).GetSize(out _baseStorageSize);
		if (size.IsFailure())
		{
			return size.Miss();
		}
		if (_baseStorageSize > 32 << _log2SizeRatio << _log2SizeRatio)
		{
			_baseStorageSize = 0L;
			return ResultFs.HierarchicalSha256BaseStorageTooLarge.Log();
		}
		_hashBuffer = hashBuffer;
		_baseStorage.Set(ref _003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<BaseStorages, ValueSubStorage>(in baseStorages, 2));
		global::System.Span<byte> span = stackalloc byte[32];
		size = _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRefReadOnly<BaseStorages, ValueSubStorage>(in baseStorages).Read(0L, span);
		if (size.IsFailure())
		{
			return size.Miss();
		}
		size = _003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<BaseStorages, ValueSubStorage>(in baseStorages, 1).GetSize(out var size2);
		if (size.IsFailure())
		{
			return size.Miss();
		}
		global::System.Span<byte> span2 = _hashBuffer.Span.Slice(0, (int)size2);
		size = _003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<BaseStorages, ValueSubStorage>(in baseStorages, 1).Read(0L, span2);
		if (size.IsFailure())
		{
			return size.Miss();
		}
		global::System.Span<byte> span3 = stackalloc byte[32];
		size = _hashGeneratorFactory.GenerateHash(span3, global::System.Span<byte>.op_Implicit(span2));
		if (size.IsFailure())
		{
			return size.Miss();
		}
		if (!CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(span3), global::System.Span<byte>.op_Implicit(span), 32))
		{
			return ResultFs.HierarchicalSha256HashVerificationFailed.Log();
		}
		return Result.Success;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		if (!Alignment.IsAligned<long>(offset, (ulong)_hashTargetBlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (!Alignment.IsAligned<int>(destination.Length, (ulong)_hashTargetBlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		long num = Math.Min(_baseStorageSize, Alignment.AlignUp<long>(offset + destination.Length, (ulong)_hashTargetBlockSize)) - offset;
		Result result = _baseStorage.Read(offset, destination.Slice(0, (int)num));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using (new ScopedThreadPriorityChanger(1, ScopedThreadPriorityChanger.Mode.Relative))
		{
			global::System.Span<byte> span = stackalloc byte[32];
			global::System.ReadOnlySpan<byte> readOnlySpan = global::System.Span<byte>.op_Implicit(_hashBuffer.Span);
			long num2 = offset;
			for (long num3 = num; num3 > 0; num3 -= num2)
			{
				long num4 = Math.Min((long)_hashTargetBlockSize, num3);
				result = _hashGeneratorFactory.GenerateHash(span, global::System.Span<byte>.op_Implicit(destination.Slice((int)(num2 - offset), (int)num4)));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
				try
				{
					if (!CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(span), readOnlySpan.Slice((int)(num2 >> _log2SizeRatio)), 32))
					{
						destination.Clear();
						return ResultFs.HierarchicalSha256HashVerificationFailed.Log();
					}
				}
				finally
				{
					scopedLock.Dispose();
				}
				num2 += num4;
			}
			return Result.Success;
		}
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		if (!Alignment.IsAligned<long>(offset, (ulong)_hashTargetBlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (!Alignment.IsAligned<int>(source.Length, (ulong)_hashTargetBlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		global::System.Span<byte> hashBuffer = stackalloc byte[32];
		global::System.Span<byte> span = _hashBuffer.Span;
		long num = Math.Min(_baseStorageSize, Alignment.AlignUp<long>(offset + source.Length, (ulong)_hashTargetBlockSize)) - offset;
		long num2 = offset;
		long num3 = num;
		while (num3 > 0)
		{
			long num4 = Math.Min((long)_hashTargetBlockSize, num3);
			Result result;
			using (new ScopedThreadPriorityChanger(1, ScopedThreadPriorityChanger.Mode.Relative))
			{
				result = _hashGeneratorFactory.GenerateHash(hashBuffer, source.Slice((int)(num2 - offset), (int)num4));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			result = _baseStorage.Write(num2, source.Slice((int)(num2 - offset), (int)num4));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
			try
			{
				hashBuffer.CopyTo(span.Slice((int)(num2 >> _log2SizeRatio), 32));
			}
			finally
			{
				scopedLock.Dispose();
			}
			num2 += num4;
			num3 -= num4;
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		return _baseStorage.Flush().Ret();
	}

	public override Result GetSize(out long size)
	{
		return _baseStorage.GetSize(out size).Ret();
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForHierarchicalSha256Storage.Log();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if (operationId == OperationId.InvalidateCache)
		{
			return _baseStorage.OperateRange(OperationId.InvalidateCache, offset, size).Ret();
		}
		if (!Alignment.IsAligned<long>(offset, (ulong)_hashTargetBlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (!Alignment.IsAligned<long>(size, (ulong)_hashTargetBlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		long size2 = Math.Min(_baseStorageSize, Alignment.AlignUp<long>(offset + size, (ulong)_hashTargetBlockSize)) - offset;
		return _baseStorage.OperateRange(outBuffer, operationId, offset, size2, inBuffer).Ret();
	}
}
