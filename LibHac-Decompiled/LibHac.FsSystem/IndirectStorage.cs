using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;

namespace LibHac.FsSystem;

/// <summary>
/// Combines multiple <see cref="T:LibHac.Fs.IStorage" />s into a single <see cref="T:LibHac.Fs.IStorage" />.
/// </summary>
/// <remarks><para>The <see cref="T:LibHac.FsSystem.IndirectStorage" />'s <see cref="T:LibHac.FsSystem.BucketTree" /> contains <see cref="T:LibHac.FsSystem.IndirectStorage.Entry" />
/// values that describe how the created storage is to be built from the base storages.</para>
/// <para>Based on nnSdk 14.3.0 (FS 14.1.0)</para></remarks>
public class IndirectStorage : IStorage
{
	[StructLayout(0, Pack = 4)]
	public struct Entry
	{
		private long VirtualOffset;

		private long PhysicalOffset;

		public int StorageIndex;

		public void SetVirtualOffset(long offset)
		{
			VirtualOffset = offset;
		}

		public readonly long GetVirtualOffset()
		{
			return VirtualOffset;
		}

		public void SetPhysicalOffset(long offset)
		{
			PhysicalOffset = offset;
		}

		public readonly long GetPhysicalOffset()
		{
			return PhysicalOffset;
		}
	}

	public struct EntryData
	{
		public long VirtualOffset;

		public long PhysicalOffset;

		public int StorageIndex;

		public void Set(in Entry entry)
		{
			VirtualOffset = entry.GetVirtualOffset();
			PhysicalOffset = entry.GetPhysicalOffset();
			StorageIndex = entry.StorageIndex;
		}
	}

	private struct ContinuousReadingEntry : BucketTree.IContinuousReadingEntry
	{
		private Entry _entry;

		public static int FragmentSizeMax => 4096;

		public readonly long GetVirtualOffset()
		{
			return _entry.GetVirtualOffset();
		}

		public readonly long GetPhysicalOffset()
		{
			return _entry.GetPhysicalOffset();
		}

		public readonly bool IsFragment()
		{
			return _entry.StorageIndex != 0;
		}
	}

	protected delegate Result OperatePerEntryFunc(ref ValueSubStorage storage, long physicalOffset, long virtualOffset, long processSize, ref OperatePerEntryClosure closure);

	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	protected ref struct OperatePerEntryClosure
	{
		public global::System.Span<byte> OutBuffer;

		public global::System.ReadOnlySpan<byte> InBuffer;

		public long Offset;

		public OperationId OperationId;

		public QueryRangeInfo InfoMerged;
	}

	public static readonly int StorageCount = 2;

	public static readonly int NodeSize = 16384;

	private BucketTree _table;

	private Array2<ValueSubStorage> _dataStorage;

	public IndirectStorage()
	{
		_table = new BucketTree();
	}

	public override void Dispose()
	{
		FinalizeObject();
		global::System.Span<ValueSubStorage> span = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage, 2);
		for (int i = 0; i < span.Length; i++)
		{
			span[i].Dispose();
		}
		_table.Dispose();
		base.Dispose();
	}

	public static long QueryHeaderStorageSize()
	{
		return BucketTree.QueryHeaderStorageSize();
	}

	public static long QueryNodeStorageSize(int entryCount)
	{
		return BucketTree.QueryNodeStorageSize(NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
	}

	public static long QueryEntryStorageSize(int entryCount)
	{
		return BucketTree.QueryEntryStorageSize(NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
	}

	public void SetStorage(int index, [In][RequiresLocation] ref ValueSubStorage storage)
	{
		_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage, 2)[index].Set(ref storage);
	}

	public void SetStorage(int index, IStorage storage, long offset, long size)
	{
		ValueSubStorage other = new ValueSubStorage(storage, offset, size);
		try
		{
			_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage, 2)[index].Set(ref other);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	protected ref ValueSubStorage GetDataStorage(int index)
	{
		return ref _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage, 2)[index];
	}

	protected BucketTree GetEntryTable()
	{
		return _table;
	}

	public bool IsInitialized()
	{
		return _table.IsInitialized();
	}

	public Result Initialize(MemoryResource allocator, [In][RequiresLocation] ref ValueSubStorage tableStorage)
	{
		BucketTree.Header reference = default(BucketTree.Header);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<BucketTree.Header>(ref reference);
		Result result = tableStorage.Read(0L, SpanHelpers.AsByteSpan(ref reference));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = reference.Verify();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long num = QueryNodeStorageSize(reference.EntryCount);
		long num2 = QueryEntryStorageSize(reference.EntryCount);
		long num3 = QueryHeaderStorageSize();
		long num4 = num + num3;
		result = tableStorage.GetSize(out var size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (size < num4 + num2)
		{
			return ResultFs.InvalidIndirectStorageBucketTreeSize.Log();
		}
		ValueSubStorage nodeStorage = new ValueSubStorage(ref tableStorage, num3, num);
		try
		{
			ValueSubStorage entryStorage = new ValueSubStorage(ref tableStorage, num4, num2);
			try
			{
				return Initialize(allocator, ref nodeStorage, ref entryStorage, reference.EntryCount);
			}
			finally
			{
				((global::System.IDisposable)entryStorage).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)nodeStorage).Dispose();
		}
	}

	public Result Initialize(MemoryResource allocator, [In][RequiresLocation] ref ValueSubStorage nodeStorage, [In][RequiresLocation] ref ValueSubStorage entryStorage, int entryCount)
	{
		return _table.Initialize(allocator, ref nodeStorage, ref entryStorage, NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
	}

	public void FinalizeObject()
	{
		if (!IsInitialized())
		{
			return;
		}
		_table.FinalizeObject();
		global::System.Span<ValueSubStorage> span = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage, 2);
		for (int i = 0; i < span.Length; i++)
		{
			ValueSubStorage other = new ValueSubStorage();
			try
			{
				span[i].Set(ref other);
			}
			finally
			{
				((global::System.IDisposable)other).Dispose();
			}
		}
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		OperatePerEntryClosure operatePerEntryClosure = default(OperatePerEntryClosure);
		operatePerEntryClosure.OutBuffer = destination;
		operatePerEntryClosure.Offset = offset;
		OperatePerEntryClosure closure = operatePerEntryClosure;
		Result result = OperatePerEntry(offset, destination.Length, enableContinuousReading: true, verifyEntryRanges: true, ref closure, delegate(ref ValueSubStorage storage, long physicalOffset, long virtualOffset, long size, ref OperatePerEntryClosure entryClosure)
		{
			int num = (int)(virtualOffset - entryClosure.Offset);
			Result result2 = storage.Read(physicalOffset, entryClosure.OutBuffer.Slice(num, (int)size));
			return result2.IsFailure() ? result2.Miss() : Result.Success;
		});
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return ResultFs.UnsupportedWriteForIndirectStorage.Log();
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		BucketTree.Offsets offsets;
		Result offsets2 = _table.GetOffsets(out offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		size = offsets.EndOffset;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForIndirectStorage.Log();
	}

	public Result GetEntryList(global::System.Span<Entry> entryBuffer, out int outputEntryCount, long offset, long size)
	{
		UnsafeHelpers.SkipParamInit<int>(out outputEntryCount);
		if (size == 0L)
		{
			outputEntryCount = 0;
			return Result.Success;
		}
		Result offsets2 = _table.GetOffsets(out var offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		if (!offsets.IsInclude(offset, size))
		{
			return ResultFs.OutOfRange.Log();
		}
		using BucketTree.Visitor visitor = new BucketTree.Visitor();
		offsets2 = _table.Find(ref visitor.Ref, offset);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		long virtualOffset = visitor.Get<Entry>().GetVirtualOffset();
		if (virtualOffset < 0 || !offsets.IsInclude(virtualOffset))
		{
			return ResultFs.InvalidIndirectEntryOffset.Log();
		}
		long num = offset + size;
		int num2 = 0;
		Entry entry = visitor.Get<Entry>();
		while (entry.GetVirtualOffset() < num)
		{
			if (entryBuffer.Length != 0)
			{
				if (num2 >= entryBuffer.Length)
				{
					break;
				}
				entryBuffer[num2] = entry;
			}
			num2++;
			if (!visitor.CanMoveNext())
			{
				break;
			}
			offsets2 = visitor.MoveNext();
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
			entry = visitor.Get<Entry>();
		}
		outputEntryCount = num2;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
		{
			if (_table.IsEmpty())
			{
				break;
			}
			Result result = _table.InvalidateCache();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			for (int i = 0; i < _dataStorage.Length; i++)
			{
				result = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage, 2)[i].OperateRange(OperationId.InvalidateCache, 0L, 9223372036854775807L);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			break;
		}
		case OperationId.QueryRange:
		{
			if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			if (size <= 0)
			{
				break;
			}
			Result offsets2 = _table.GetOffsets(out var offsets);
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
			if (!offsets.IsInclude(offset, size))
			{
				return ResultFs.OutOfRange.Log();
			}
			if (_table.IsEmpty())
			{
				break;
			}
			OperatePerEntryClosure operatePerEntryClosure = default(OperatePerEntryClosure);
			operatePerEntryClosure.OperationId = operationId;
			operatePerEntryClosure.InBuffer = inBuffer;
			OperatePerEntryClosure closure2 = operatePerEntryClosure;
			offsets2 = OperatePerEntry(offset, size, enableContinuousReading: false, verifyEntryRanges: true, ref closure2, delegate(ref ValueSubStorage storage, long physicalOffset, long virtualOffset, long processSize, ref OperatePerEntryClosure closure)
			{
				QueryRangeInfo reference = default(QueryRangeInfo);
				global::System.Runtime.CompilerServices.Unsafe.SkipInit<QueryRangeInfo>(ref reference);
				Result result2 = storage.OperateRange(SpanHelpers.AsByteSpan(ref reference), closure.OperationId, physicalOffset, processSize, closure.InBuffer);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				closure.InfoMerged.Merge(in reference);
				return Result.Success;
			});
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
			SpanHelpers.AsByteSpan(ref closure2.InfoMerged).CopyTo(outBuffer);
			break;
		}
		default:
			return ResultFs.UnsupportedOperateRangeForIndirectStorage.Log();
		}
		return Result.Success;
	}

	protected Result OperatePerEntry(long offset, long size, bool enableContinuousReading, bool verifyEntryRanges, ref OperatePerEntryClosure closure, OperatePerEntryFunc func)
	{
		if (size == 0L)
		{
			return Result.Success;
		}
		Result offsets2 = _table.GetOffsets(out var offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		if (!offsets.IsInclude(offset, size))
		{
			return ResultFs.OutOfRange.Log();
		}
		using BucketTree.Visitor visitor = new BucketTree.Visitor();
		offsets2 = _table.Find(ref visitor.Ref, offset);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		long virtualOffset = visitor.Get<Entry>().GetVirtualOffset();
		if (virtualOffset < 0 || !offsets.IsInclude(virtualOffset))
		{
			return ResultFs.InvalidIndirectEntryOffset.Log();
		}
		long num = offset;
		long num2 = offset + size;
		BucketTree.ContinuousReadingInfo info = default(BucketTree.ContinuousReadingInfo);
		long num8;
		for (; num < num2; num += num8)
		{
			Entry entry = visitor.Get<Entry>();
			long virtualOffset2 = entry.GetVirtualOffset();
			if (virtualOffset2 > num)
			{
				return ResultFs.InvalidIndirectEntryOffset.Log();
			}
			if (entry.StorageIndex < 0 || entry.StorageIndex >= StorageCount)
			{
				return ResultFs.InvalidIndirectEntryStorageIndex.Log();
			}
			if (enableContinuousReading)
			{
				if (info.CheckNeedScan())
				{
					offsets2 = visitor.ScanContinuousReading<ContinuousReadingEntry>(out info, num, num2 - num);
					if (offsets2.IsFailure())
					{
						return offsets2.Miss();
					}
				}
				if (info.CanDo())
				{
					if (entry.StorageIndex != 0)
					{
						return ResultFs.InvalidIndirectStorageIndex.Log();
					}
					long num3 = num - virtualOffset2;
					long physicalOffset = entry.GetPhysicalOffset();
					long num4 = physicalOffset + num3;
					long readSize = info.GetReadSize();
					if (verifyEntryRanges)
					{
						offsets2 = _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage).GetSize(out var size2);
						if (offsets2.IsFailure())
						{
							return offsets2.Miss();
						}
						if (physicalOffset < 0 || physicalOffset > size2)
						{
							return ResultFs.InvalidIndirectEntryOffset.Log();
						}
						if (num4 + readSize > size2)
						{
							return ResultFs.InvalidIndirectStorageSize.Log();
						}
					}
					offsets2 = func(ref _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage), num4, num, readSize, ref closure);
					if (offsets2.IsFailure())
					{
						return offsets2.Miss();
					}
					info.Done();
				}
			}
			long num5;
			if (visitor.CanMoveNext())
			{
				offsets2 = visitor.MoveNext();
				if (offsets2.IsFailure())
				{
					return offsets2.Miss();
				}
				num5 = visitor.Get<Entry>().GetVirtualOffset();
				if (!offsets.IsInclude(num5))
				{
					return ResultFs.InvalidIndirectEntryOffset.Log();
				}
			}
			else
			{
				num5 = offsets.EndOffset;
			}
			if (num >= num5)
			{
				return ResultFs.InvalidIndirectEntryOffset.Log();
			}
			long num6 = num - virtualOffset2;
			long num7 = num5 - virtualOffset2 - num6;
			num8 = Math.Min(num2 - num, num7);
			if (enableContinuousReading && info.IsDone() && entry.StorageIndex == 0)
			{
				continue;
			}
			long physicalOffset2 = entry.GetPhysicalOffset();
			long num9 = physicalOffset2 + num6;
			global::System.Span<ValueSubStorage> span;
			if (verifyEntryRanges)
			{
				span = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage, 2);
				offsets2 = span[entry.StorageIndex].GetSize(out var size3);
				if (offsets2.IsFailure())
				{
					return offsets2.Miss();
				}
				if (physicalOffset2 < 0 || physicalOffset2 > size3)
				{
					return ResultFs.IndirectStorageCorrupted.Log();
				}
				if (num9 + num8 > size3)
				{
					return ResultFs.IndirectStorageCorrupted.Log();
				}
			}
			span = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<ValueSubStorage>, ValueSubStorage>(ref _dataStorage, 2);
			offsets2 = func(ref span[entry.StorageIndex], num9, num, num8, ref closure);
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
		}
		return Result.Success;
	}
}
