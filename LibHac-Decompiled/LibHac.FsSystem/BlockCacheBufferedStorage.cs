using System;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.FsSystem.Impl;
using LibHac.Mem;
using LibHac.Os;

namespace LibHac.FsSystem;

public class BlockCacheBufferedStorage : IStorage
{
	public struct CacheEntry : IBlockCacheManagerEntry<AccessRange>
	{
		[field: CompilerGenerated]
		public AccessRange Range
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		public bool IsValid
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public bool IsWriteBack
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public bool IsCached
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public bool IsFlushing
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public short Age
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public ulong Handle
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public Buffer Buffer
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		public void Invalidate()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly bool IsAllocated()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	public struct AccessRange : IBlockCacheManagerRange
	{
		[field: CompilerGenerated]
		public long Offset
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public long Size
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		public readonly long GetEndOffset()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly long IsIncluded(long offset)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	private SdkRecursiveMutex _mutex;

	private IStorage _storageData;

	private Result _lastResult;

	private long _sizeBytesData;

	private int _sizeBytesVerificationBlock;

	private int _shiftBytesVerificationBlock;

	private int _flags;

	private int _bufferLevel;

	private BlockCacheManager<CacheEntry, AccessRange> _cacheManager;

	private bool _isWritable;

	public BlockCacheBufferedStorage()
	{
		_bufferLevel = -1;
		_cacheManager = new BlockCacheManager<CacheEntry, AccessRange>();
	}

	public override void Dispose()
	{
		FinalizeObject();
		_cacheManager.Dispose();
		base.Dispose();
	}

	public bool IsEnabledKeepBurstMode()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void SetKeepBurstMode(bool isEnabled)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void SetRealDataCache(bool isEnabled)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(IBufferManager bufferManager, SdkRecursiveMutex mutex, IStorage data, long dataSize, int sizeBytesVerificationBlock, int maxCacheEntries, bool useRealDataCache, sbyte bufferLevel, bool useKeepBurstMode, bool isWritable)
	{
		Result result = _cacheManager.Initialize(bufferManager, maxCacheEntries);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_mutex = mutex;
		_storageData = data;
		_sizeBytesData = dataSize;
		_sizeBytesVerificationBlock = sizeBytesVerificationBlock;
		_lastResult = Result.Success;
		_flags = 0;
		_bufferLevel = bufferLevel;
		_isWritable = isWritable;
		_shiftBytesVerificationBlock = BitmapUtils.ILog2((uint)sizeBytesVerificationBlock);
		SetKeepBurstMode(useKeepBurstMode);
		SetRealDataCache(useRealDataCache);
		return Result.Success;
	}

	public void FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result GetSize(out long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result SetSize(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Flush()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Commit()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OnRollback()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FillZeroImpl(long offset, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result DestroySignatureImpl(long offset, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result InvalidateImpl()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result QueryRangeImpl(global::System.Span<byte> outBuffer, long offset, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result GetAssociateBuffer(out Buffer outRange, out CacheEntry outEntry, long offset, int idealSize, bool isAllocateForWrite)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result StoreOrDestroyBuffer(in Buffer memoryRange, ref CacheEntry entry)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result StoreOrDestroyBuffer(out int outCacheIndex, in Buffer memoryRange, ref CacheEntry entry)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FlushCacheEntry(int index, bool isWithInvalidate)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FlushRangeCacheEntries(long offset, long size, bool isWithInvalidate)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FlushAllCacheEntries()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ControlDirtiness()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result UpdateLastResult(Result result)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ReadHeadCache(out Buffer outMemoryRange, out CacheEntry outEntry, out bool outIsCacheNeeded, ref long offset, ref long offsetAligned, long offsetAlignedEnd, ref global::System.Span<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ReadTailCache(out Buffer outMemoryRange, out CacheEntry outEntry, out bool outIsCacheNeeded, long offset, long offsetAligned, long offsetAlignedEnd, global::System.Span<byte> buffer, ref long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result BulkRead(long offset, global::System.Span<byte> buffer, ref Buffer memoryRangeHead, ref Buffer memoryRangeTail, ref CacheEntry entryHead, ref CacheEntry entryTail, bool isHeadCacheNeeded, bool isTailCacheNeeded)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
