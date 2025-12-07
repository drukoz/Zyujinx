using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.FsSystem.Impl;
using LibHac.Mem;
using LibHac.Os;

namespace LibHac.FsSystem;

public class CompressedStorage : IStorage, IAsynchronousAccessSplitter, global::System.IDisposable
{
	public class CompressedStorageCore : global::System.IDisposable
	{
		public delegate Result OperatePerEntryFunc(out bool isContinuous, in Entry entry, long virtualDataSize, long offsetInEntry, long readSize);

		public delegate Result OperateEntryFunc(long offset, long size);

		public delegate Result ReadImplFunc(global::System.Span<byte> buffer);

		public delegate Result ReadFunc(long sizeBufferRequired, ReadImplFunc readImplFunc);

		private long _blockSizeMax;

		private long _continuousReadingSizeMax;

		private readonly BucketTree _bucketTree;

		private ValueSubStorage _dataStorage;

		private GetDecompressorFunction _getDecompressorFunction;

		public CompressedStorageCore()
		{
			_bucketTree = new BucketTree();
			_dataStorage = new ValueSubStorage();
		}

		public void Dispose()
		{
			FinalizeObject();
			_dataStorage.Dispose();
			_bucketTree.Dispose();
		}

		private bool IsInitialized()
		{
			return _bucketTree.IsInitialized();
		}

		public Result GetSize(out long size)
		{
			Assert.SdkRequiresNotNullOut<long>(out size, "size", "GetSize", "/_/src/LibHac/FsSystem/CompressedStorage.cs", 43);
			BucketTree.Offsets offsets;
			Result offsets2 = _bucketTree.GetOffsets(out offsets);
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
			size = offsets.EndOffset;
			return Result.Success;
		}

		public Result OperatePerEntry(long offset, long size, OperatePerEntryFunc func)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result OperateEntry(long offset, long size, OperatePerEntryFunc func)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Initialize(MemoryResource allocatorForBucketTree, [In][RequiresLocation] ref ValueSubStorage dataStorage, [In][RequiresLocation] ref ValueSubStorage nodeStorage, [In][RequiresLocation] ref ValueSubStorage entryStorage, int bucketTreeEntryCount, long blockSizeMax, long continuousReadingSizeMax, GetDecompressorFunction getDecompressorFunc)
		{
			Result result = _bucketTree.Initialize(allocatorForBucketTree, ref nodeStorage, ref entryStorage, NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), bucketTreeEntryCount);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_blockSizeMax = blockSizeMax;
			_continuousReadingSizeMax = continuousReadingSizeMax;
			_dataStorage.Set(ref dataStorage);
			_getDecompressorFunction = getDecompressorFunc;
			return Result.Success;
		}

		public void FinalizeObject()
		{
			if (IsInitialized())
			{
				_bucketTree.FinalizeObject();
				ValueSubStorage other = new ValueSubStorage();
				try
				{
					_dataStorage.Set(ref other);
				}
				finally
				{
					((global::System.IDisposable)other).Dispose();
				}
			}
		}

		public Result Read(long offset, long size, ReadFunc func)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Invalidate()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result QueryRange(global::System.Span<byte> buffer, long offset, long size)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result QueryAppropriateOffsetForAsynchronousAccess(out long offsetAppropriate, long offset, long accessSize, long alignmentSize)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		private DecompressorFunction GetDecompressor(CompressionType type)
		{
			if (CompressionTypeUtility.IsUnknownType(type))
			{
				return null;
			}
			return _getDecompressorFunction(type);
		}
	}

	public class CacheManager : global::System.IDisposable
	{
		public struct CacheEntry : IBlockCacheManagerEntry<Range>
		{
			[field: CompilerGenerated]
			public Range Range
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

			[field: CompilerGenerated]
			public bool IsValid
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
			public short Age
			{
				[CompilerGenerated]
				get;
				[CompilerGenerated]
				set;
			}

			public bool IsWriteBack
			{
				get
				{
					return false;
				}
				set
				{
				}
			}

			public bool IsFlushing
			{
				set
				{
				}
			}

			public void Invalidate()
			{
			}

			public readonly bool IsAllocated()
			{
				if (IsValid)
				{
					return Handle != 0;
				}
				return false;
			}
		}

		public struct Range : IBlockCacheManagerRange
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
			public uint Size
			{
				[CompilerGenerated]
				get;
				[CompilerGenerated]
				set;
			}

			public readonly long GetEndOffset()
			{
				return Offset + Size;
			}

			public readonly bool IsIncluded(long offset)
			{
				if (Offset <= offset)
				{
					return offset < GetEndOffset();
				}
				return false;
			}
		}

		public struct AccessRange
		{
			public long VirtualOffset;

			public long VirtualSize;

			public uint PhysicalSize;

			public bool IsBlockAlignmentRequired;

			public readonly long GetEndVirtualOffset()
			{
				return VirtualOffset + VirtualSize;
			}
		}

		private long _cacheSize0;

		private long _cacheSize1;

		private SdkMutexType _mutex;

		private BlockCacheManager<CacheEntry, Range> _cacheManager;

		private long _storageSize;

		public CacheManager()
		{
			_mutex = new SdkMutexType();
			_cacheManager = new BlockCacheManager<CacheEntry, Range>();
			_storageSize = 0L;
		}

		public void Dispose()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Initialize(IBufferManager allocator, long storageSize, long cacheSize0, long cacheSize1, int maxCacheEntries)
		{
			Result result = _cacheManager.Initialize(allocator, maxCacheEntries);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_storageSize = storageSize;
			_cacheSize0 = cacheSize0;
			_cacheSize1 = cacheSize1;
			return Result.Success;
		}

		public void FinalizeObject()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Invalidate()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Read(CompressedStorageCore core, long offset, global::System.Span<byte> buffer)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		private Result FindBufferImpl(out Buffer buffer, out CacheEntry entry, long offset)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		private Result FindBuffer(out Buffer buffer, out CacheEntry entry, long offset)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		private Result FindOrAllocateBuffer(out Buffer buffer, out CacheEntry entry, long offset, ulong size)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		private void StoreAssociateBuffer(Buffer buffer, in CacheEntry entry)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		private Result ReadHeadCache(CompressedStorageCore core, ref long offset, ref global::System.Span<byte> buffer, ref AccessRange headRange, in AccessRange endRange)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		private Result ReadTailCache(CompressedStorageCore core, long offset, global::System.Span<byte> buffer, in AccessRange headRange, ref AccessRange endRange)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	public struct Entry
	{
		public long VirtualOffset;

		public long PhysicalOffset;

		public CompressionType CompressionType;

		public sbyte CompressionLevel;

		public uint PhysicalSize;

		public readonly long GetPhysicalSize()
		{
			return PhysicalSize;
		}
	}

	public static readonly int NodeSize = 16384;

	private CompressedStorageCore _core;

	private CacheManager _cacheManager;

	public static long QueryEntryStorageSize(int entryCount)
	{
		return BucketTree.QueryEntryStorageSize(NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
	}

	public static long QueryNodeStorageSize(int entryCount)
	{
		return BucketTree.QueryNodeStorageSize(NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
	}

	public CompressedStorage()
	{
		_core = new CompressedStorageCore();
		_cacheManager = new CacheManager();
	}

	public override void Dispose()
	{
		FinalizeObject();
		_cacheManager.Dispose();
		_core.Dispose();
		base.Dispose();
	}

	public Result Initialize(MemoryResource allocatorForBucketTree, IBufferManager allocatorForCacheManager, [In][RequiresLocation] ref ValueSubStorage dataStorage, [In][RequiresLocation] ref ValueSubStorage nodeStorage, [In][RequiresLocation] ref ValueSubStorage entryStorage, int bucketTreeEntryCount, long blockSizeMax, long continuousReadingSizeMax, GetDecompressorFunction getDecompressorFunc, long cacheSize0, long cacheSize1, int maxCacheEntries)
	{
		Result result = _core.Initialize(allocatorForBucketTree, ref dataStorage, ref nodeStorage, ref entryStorage, bucketTreeEntryCount, blockSizeMax, continuousReadingSizeMax, getDecompressorFunc);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _core.GetSize(out var size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _cacheManager.Initialize(allocatorForCacheManager, size, cacheSize0, cacheSize1, maxCacheEntries);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public void FinalizeObject()
	{
		_cacheManager.FinalizeObject();
		_core.FinalizeObject();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		Result result = _cacheManager.Read(_core, offset, destination);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return ResultFs.UnsupportedWriteForCompressedStorage.Log();
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForIndirectStorage.Log();
	}

	public override Result GetSize(out long size)
	{
		Result size2 = _core.GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
		{
			_cacheManager.Invalidate();
			Result result2 = _core.Invalidate();
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			break;
		}
		case OperationId.QueryRange:
		{
			Result result = _core.QueryRange(outBuffer, offset, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			break;
		}
		default:
			return ResultFs.UnsupportedOperateRangeForCompressedStorage.Log();
		}
		return Result.Success;
	}

	public Result QueryAppropriateOffset(out long offsetAppropriate, long startOffset, long accessSize, long alignmentSize)
	{
		Result result = _core.QueryAppropriateOffsetForAsynchronousAccess(out offsetAppropriate, startOffset, accessSize, alignmentSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
