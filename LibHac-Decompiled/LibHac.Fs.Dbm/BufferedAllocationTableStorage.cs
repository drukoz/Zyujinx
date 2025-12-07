using System;
using System.Collections.Generic;
using LibHac.Common.FixedArrays;
using LibHac.Mem;

namespace LibHac.Fs.Dbm;

public class BufferedAllocationTableStorage : AllocationTableStorage
{
	public struct CacheEntry
	{
		public Buffer Buffer;

		public long Offset;

		public long Handle;
	}

	public struct CacheEntriesNode
	{
		public ValueTuple<ulong, ulong> MemoryRange;

		public Array16<CacheEntry> Entries;
	}

	private LinkedList<CacheEntriesNode> _cacheEntriesList;

	private int _enableCount;

	private IBufferManager _bufferManager;

	public BufferedAllocationTableStorage()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result InitializeBuffered(AllocationTable allocationTable, uint index, long blockSize, in ValueSubStorage dataStorage, IBufferManager bufferManager)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void FinalizeObject()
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

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void UpdateCache(long offset, global::System.ReadOnlySpan<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void InvalidateCache(long offset, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void DeallocateCache(ref CacheEntry cache)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void AcquireCacheBuffer(out CacheEntry outCache)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void ExtendCacheLife(LinkedListNode<CacheEntriesNode> iterator, int index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void EnterHoldingCacheSection()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void LeaveHoldingCacheSection()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private LinkedListNode<CacheEntriesNode> AllocateCacheEntries()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
