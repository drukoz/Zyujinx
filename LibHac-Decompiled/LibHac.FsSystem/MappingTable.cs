using System;
using LibHac.Fs;

namespace LibHac.FsSystem;

public class MappingTable : global::System.IDisposable
{
	private struct MappingEntry
	{
		public uint PhysicalIndex;

		public uint VirtualIndex;
	}

	public struct Iterator
	{
		public uint VirtualIndex;

		public uint PhysicalIndex;

		public uint CountContinue;

		public uint CountRemain;

		public Iterator()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly uint GetBlockCount()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly uint GetPhysicalIndex()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	private uint _version;

	private uint _mappingEntryCount;

	private uint _journalBlockCount;

	private ValueSubStorage _tableStorage;

	private ValueSubStorage _bitmapUpdatedPhysicalStorage;

	private ValueSubStorage _bitmapUpdatedVirtualStorage;

	private ValueSubStorage _bitmapUnassignedStorage;

	private Bitmap _bitmapUpdatedPhysical;

	private Bitmap _bitmapUpdatedVirtual;

	private Bitmap _bitmapUnassigned;

	public MappingTable()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private uint GetTotalBlockCount()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static uint GetValidIndex(uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static bool IsPhysicalIndex(uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static uint PhysicalIndex(uint virtualIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static uint MakeIndex(long value)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void QueryMappingMetaSize(out long outTableSize, out long outBitmapSizeUpdatedPhysical, out long outBitmapSizeUpdatedVirtual, out long outBitmapSizeUnassigned, uint availableBlocks, uint journalBlocks)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(SubStorage storageMappingControlArea, SubStorage storageTable, SubStorage storageBitmapPhysical, SubStorage storageBitmapVirtual, SubStorage storageBitmapUnassigned, uint blockCountAvailableArea, uint blockCountReservedArea)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Expand(SubStorage storageMappingControlArea, SubStorage storageTable, SubStorage storageBitmapPhysical, SubStorage storageBitmapVirtual, SubStorage storageBitmapUnassigned, uint blockCountAreaNew, uint blockCountReservedAreaNew)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(SubStorage storageMappingControlArea, SubStorage storageTable, SubStorage storageBitmapPhysical, SubStorage storageBitmapVirtual, SubStorage storageBitmapUnassigned)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CheckPhysicalIndex(uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CheckVirtualIndex(uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ReadMappingEntry(out MappingEntry outValue, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ReadMappingEntries(global::System.Span<MappingEntry> buffer, uint index, int count)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result WriteMappingEntry(in MappingEntry entry, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result WriteMappingEntries(global::System.ReadOnlySpan<MappingEntry> entries, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetPhysicalIndex(out uint outValue, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result MarkAssignment(out uint outIndexDst, out uint outCountAssign, uint index, uint count)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result MarkUpdateRecursively(out bool outNeedCopyHead, out uint outHeadSrc, out uint outHeadDst, out bool outNeedCopyTail, out uint outTailSrc, out uint outTailDst, uint index, uint count)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result MarkUpdate(out bool outNeedCopyHead, out uint outHeadSrc, out uint outHeadDst, out bool outNeedCopyTail, out uint outTailSrc, out uint outTailDst, uint index, uint count)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result MakeIterator(out Iterator outIterator, uint index, uint count)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result UpdateIterator(ref Iterator it)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result InvalidateCache()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result UpdateMapTable(uint physicalIndex, uint virtualIndex, uint countContinue)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result AddUnassignedListIteratively(bool useVirtualIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result AddUnassignedList(uint index, uint count, bool useVirtualIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Commit()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Rollback()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result GetUnassignedCount(out uint outCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
