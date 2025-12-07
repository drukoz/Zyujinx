using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSystem;

/// <summary>
/// Caches reads to a base <see cref="T:LibHac.Fs.IStorage" /> using a least-recently-used cache of data blocks.
/// The offset and size read from the storage must be aligned to multiples of the block size.
/// Only reads that access a single block will use the cache. Reads that access multiple blocks will
/// be passed down to the base <see cref="T:LibHac.Fs.IStorage" /> to be handled without caching.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class ReadOnlyBlockCacheStorage : IStorage
{
	private SdkMutexType _mutex;

	private LruListCache<long, global::System.Memory<byte>> _blockCache;

	private SharedRef<IStorage> _baseStorage;

	private int _blockSize;

	public ReadOnlyBlockCacheStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, int blockSize, global::System.Memory<byte> buffer, int cacheBlockCount)
	{
		_baseStorage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
		_blockSize = blockSize;
		_blockCache = new LruListCache<long, global::System.Memory<byte>>();
		_mutex = new SdkMutexType();
		for (int i = 0; i < cacheBlockCount; i++)
		{
			LinkedListNode<LruListCache<long, global::System.Memory<byte>>.Node> node = new LinkedListNode<LruListCache<long, global::System.Memory<byte>>.Node>(new LruListCache<long, global::System.Memory<byte>>.Node(buffer.Slice(i * blockSize, blockSize)));
			_blockCache.PushMruNode(node, -1L);
		}
	}

	public override void Dispose()
	{
		_blockCache.DeleteAllNodes();
		_baseStorage.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == _blockSize)
		{
			ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
			try
			{
				if (_blockCache.FindValueAndUpdateMru(out var value, offset / _blockSize))
				{
					value.Span.CopyTo(destination);
					return Result.Success;
				}
			}
			finally
			{
				scopedLock.Dispose();
			}
			Result result = _baseStorage.Get.Read(offset, destination);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
			try
			{
				LinkedListNode<LruListCache<long, global::System.Memory<byte>>.Node> val = _blockCache.PopLruNode();
				destination.CopyTo(val.ValueRef.Value.Span);
				_blockCache.PushMruNode(val, offset / _blockSize);
			}
			finally
			{
				scopedLock.Dispose();
			}
			return Result.Success;
		}
		return _baseStorage.Get.Read(offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return ResultFs.UnsupportedWriteForReadOnlyBlockCacheStorage.Log();
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForReadOnlyBlockCacheStorage.Log();
	}

	public override Result GetSize(out long size)
	{
		return _baseStorage.Get.GetSize(out size);
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if (operationId == OperationId.InvalidateCache)
		{
			ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
			try
			{
				int size2 = _blockCache.GetSize();
				for (int i = 0; i < size2; i++)
				{
					LinkedListNode<LruListCache<long, global::System.Memory<byte>>.Node> node = _blockCache.PopLruNode();
					_blockCache.PushMruNode(node, -1L);
				}
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		return _baseStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
	}
}
