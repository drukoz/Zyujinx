using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class AllocationTable
{
	private const int FreeListEntryIndex = 0;

	private const int EntrySize = 8;

	[field: CompilerGenerated]
	private IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage HeaderStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public AllocationTableHeader Header
	{
		[CompilerGenerated]
		get;
	}

	public IStorage GetBaseStorage()
	{
		return BaseStorage;
	}

	public IStorage GetHeaderStorage()
	{
		return HeaderStorage;
	}

	public AllocationTable(IStorage storage, IStorage header)
	{
		BaseStorage = storage;
		HeaderStorage = header;
		Header = new AllocationTableHeader(HeaderStorage);
	}

	public void ReadEntry(int blockIndex, out int next, out int previous, out int length)
	{
		int num = BlockToEntryIndex(blockIndex);
		global::System.Span<AllocationTableEntry> entries = stackalloc AllocationTableEntry[2];
		ReadEntries(num, entries);
		if (entries[0].IsSingleBlockSegment())
		{
			length = 1;
			if (entries[0].IsRangeEntry())
			{
				ThrowHelper.ThrowResult(ResultFs.InvalidAllocationTableChainEntry.Value);
			}
		}
		else
		{
			length = entries[1].Next - num + 1;
		}
		if (entries[0].IsListEnd())
		{
			next = -1;
		}
		else
		{
			next = EntryIndexToBlock(entries[0].GetNext());
		}
		if (entries[0].IsListStart())
		{
			previous = -1;
		}
		else
		{
			previous = EntryIndexToBlock(entries[0].GetPrev());
		}
	}

	public int GetFreeListBlockIndex()
	{
		return EntryIndexToBlock(GetFreeListEntryIndex());
	}

	public void SetFreeListBlockIndex(int headBlockIndex)
	{
		SetFreeListEntryIndex(BlockToEntryIndex(headBlockIndex));
	}

	public int GetFreeListEntryIndex()
	{
		return ReadEntry(0).GetNext();
	}

	public void SetFreeListEntryIndex(int headBlockIndex)
	{
		AllocationTableEntry allocationTableEntry = default(AllocationTableEntry);
		allocationTableEntry.Next = headBlockIndex;
		AllocationTableEntry entry = allocationTableEntry;
		WriteEntry(0, entry);
	}

	public int Allocate(int blockCount)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		if (blockCount <= 0)
		{
			throw new ArgumentOutOfRangeException("blockCount");
		}
		int freeListBlockIndex = GetFreeListBlockIndex();
		int num = Trim(freeListBlockIndex, blockCount);
		if (num == -1)
		{
			return -1;
		}
		SetFreeListBlockIndex(num);
		return freeListBlockIndex;
	}

	public void Free(int listBlockIndex)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		int num = BlockToEntryIndex(listBlockIndex);
		if (!ReadEntry(num).IsListStart())
		{
			throw new ArgumentOutOfRangeException("listBlockIndex", "The block to free must be the start of a list.");
		}
		int freeListEntryIndex = GetFreeListEntryIndex();
		if (freeListEntryIndex == 0)
		{
			SetFreeListEntryIndex(num);
			return;
		}
		Join(listBlockIndex, EntryIndexToBlock(freeListEntryIndex));
		SetFreeListBlockIndex(listBlockIndex);
	}

	/// <summary>
	/// Combines 2 lists into one list. The second list will be attached to the end of the first list.
	/// </summary>
	/// <param name="frontListBlockIndex">The index of the start block of the first list.</param>
	/// <param name="backListBlockIndex">The index of the start block of the second list.</param>
	public void Join(int frontListBlockIndex, int backListBlockIndex)
	{
		int entryIndex = BlockToEntryIndex(frontListBlockIndex);
		int num = BlockToEntryIndex(backListBlockIndex);
		int listTail = GetListTail(entryIndex);
		AllocationTableEntry entry = ReadEntry(listTail);
		AllocationTableEntry entry2 = ReadEntry(num);
		entry.SetNext(num);
		entry2.SetPrev(listTail);
		WriteEntry(listTail, entry);
		WriteEntry(num, entry2);
	}

	/// <summary>
	/// Trims an existing list to the specified length and returns the excess blocks as a new list.
	/// </summary>
	/// <param name="listHeadBlockIndex">The starting block of the list to trim.</param>
	/// <param name="newListLength">The length in blocks that the list will be shortened to.</param>
	/// <returns>The index of the head node of the removed blocks.</returns>
	public int Trim(int listHeadBlockIndex, int newListLength)
	{
		int num = newListLength;
		int num2 = BlockToEntryIndex(listHeadBlockIndex);
		int num3 = -1;
		int num4 = -1;
		while (num > 0)
		{
			if (num2 == 0)
			{
				return -1;
			}
			int num5 = num2;
			ReadEntry(EntryIndexToBlock(num5), out var next, out var _, out var length);
			num2 = BlockToEntryIndex(next);
			if (length == num)
			{
				num3 = num5;
				num4 = num2;
			}
			else if (length > num)
			{
				Split(EntryIndexToBlock(num5), num);
				num3 = num5;
				num4 = num5 + num;
			}
			num -= length;
		}
		if (num3 == -1 || num4 == -1)
		{
			return -1;
		}
		AllocationTableEntry entry = ReadEntry(num3);
		AllocationTableEntry entry2 = ReadEntry(num4);
		entry.SetNext(0);
		entry2.MakeListStart();
		WriteEntry(num3, entry);
		WriteEntry(num4, entry2);
		return EntryIndexToBlock(num4);
	}

	/// <summary>
	/// Splits a single list segment into 2 segments. The sequence of blocks in the full list will remain the same.
	/// </summary>
	/// <param name="segmentBlockIndex">The block index of the segment to split.</param>
	/// <param name="firstSubSegmentLength">The length of the first subsegment.</param>
	public void Split(int segmentBlockIndex, int firstSubSegmentLength)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		int num = BlockToEntryIndex(segmentBlockIndex);
		AllocationTableEntry entry = ReadEntry(num);
		if (!entry.IsMultiBlockSegment())
		{
			throw new ArgumentException("Cannot split a single-entry segment.");
		}
		AllocationTableEntry entry2 = ReadEntry(num + 1);
		int num2 = entry2.GetNext() - entry2.GetPrev() + 1;
		if (firstSubSegmentLength >= num2)
		{
			throw new ArgumentOutOfRangeException("firstSubSegmentLength", $"Requested sub-segment length ({firstSubSegmentLength}) must be less than the full segment length ({num2})");
		}
		int num3 = num + firstSubSegmentLength;
		int num4 = num2 - firstSubSegmentLength;
		AllocationTableEntry entry3 = default(AllocationTableEntry);
		entry3.SetPrev(num);
		entry3.SetNext(entry.GetNext());
		entry.SetNext(num3);
		if (!entry3.IsListEnd())
		{
			AllocationTableEntry entry4 = ReadEntry(entry3.GetNext());
			entry4.SetPrev(num3);
			WriteEntry(entry3.GetNext(), entry4);
		}
		if (num4 > 1)
		{
			entry3.MakeMultiBlockSegment();
			AllocationTableEntry entry5 = default(AllocationTableEntry);
			entry5.SetRange(num3, num3 + num4 - 1);
			WriteEntry(num3 + 1, entry5);
			WriteEntry(num3 + num4 - 1, entry5);
		}
		WriteEntry(num3, entry3);
		if (firstSubSegmentLength == 1)
		{
			entry.MakeSingleBlockSegment();
		}
		else
		{
			entry2.SetRange(num, num + firstSubSegmentLength - 1);
			WriteEntry(num + 1, entry2);
			WriteEntry(num + firstSubSegmentLength - 1, entry2);
		}
		WriteEntry(num, entry);
	}

	public int GetFreeListLength()
	{
		int freeListBlockIndex = GetFreeListBlockIndex();
		if (freeListBlockIndex == -1)
		{
			return 0;
		}
		return GetListLength(freeListBlockIndex);
	}

	public int GetListLength(int blockIndex)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		int next = blockIndex;
		int num = 0;
		int allocationTableBlockCount = Header.AllocationTableBlockCount;
		int num2 = 0;
		while (next != -1)
		{
			ReadEntry(next, out next, out var _, out var length);
			num += length;
			num2++;
			if (num2 > allocationTableBlockCount)
			{
				throw new InvalidDataException("Cycle detected in allocation table.");
			}
		}
		return num;
	}

	public void FsTrimList(int blockIndex)
	{
		int num = blockIndex;
		int allocationTableBlockCount = Header.AllocationTableBlockCount;
		int num2 = 0;
		while (num != -1)
		{
			ReadEntry(num, out var next, out var _, out var length);
			if (length > 3)
			{
				int num3 = BlockToEntryIndex(num + 2) * 8;
				int num4 = (length - 3) * 8;
				BaseStorage.Slice(num3, num4).Fill(0);
			}
			num2++;
			if (num2 > allocationTableBlockCount)
			{
				break;
			}
			num = next;
		}
	}

	public void FsTrim()
	{
		int num = BlockToEntryIndex(Header.AllocationTableBlockCount) * 8;
		BaseStorage.Slice(num).Fill(0);
	}

	private void ReadEntries(int entryIndex, global::System.Span<AllocationTableEntry> entries)
	{
		int num = ((entryIndex == BlockToEntryIndex(Header.AllocationTableBlockCount) - 1) ? 1 : 2);
		int num2 = entryIndex * 8;
		global::System.Span<byte> destination = MemoryMarshal.Cast<AllocationTableEntry, byte>(entries.Slice(0, num));
		BaseStorage.Read(num2, destination).ThrowIfFailure();
	}

	private AllocationTableEntry ReadEntry(int entryIndex)
	{
		global::System.Span<byte> span = stackalloc byte[8];
		int num = entryIndex * 8;
		BaseStorage.Read(num, span).ThrowIfFailure();
		return GetEntryFromBytes(span);
	}

	private void WriteEntry(int entryIndex, AllocationTableEntry entry)
	{
		global::System.Span<byte> span = stackalloc byte[8];
		int num = entryIndex * 8;
		GetEntryFromBytes(span) = entry;
		BaseStorage.Write(num, global::System.Span<byte>.op_Implicit(span)).ThrowIfFailure();
	}

	private int GetListHead(int entryIndex)
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		int num = entryIndex;
		int allocationTableBlockCount = Header.AllocationTableBlockCount;
		int num2 = 0;
		AllocationTableEntry allocationTableEntry = ReadEntry(entryIndex);
		while (!allocationTableEntry.IsListStart())
		{
			num2++;
			num = allocationTableEntry.Prev & 0x7FFFFFFF;
			allocationTableEntry = ReadEntry(num);
			if (num2 > allocationTableBlockCount)
			{
				throw new InvalidDataException("Cycle detected in allocation table.");
			}
		}
		return num;
	}

	private int GetListTail(int entryIndex)
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		int num = entryIndex;
		int allocationTableBlockCount = Header.AllocationTableBlockCount;
		int num2 = 0;
		AllocationTableEntry allocationTableEntry = ReadEntry(entryIndex);
		while (!allocationTableEntry.IsListEnd())
		{
			num2++;
			num = allocationTableEntry.Next & 0x7FFFFFFF;
			allocationTableEntry = ReadEntry(num);
			if (num2 > allocationTableBlockCount)
			{
				throw new InvalidDataException("Cycle detected in allocation table.");
			}
		}
		return num;
	}

	private static ref AllocationTableEntry GetEntryFromBytes(global::System.Span<byte> entry)
	{
		return ref MemoryMarshal.Cast<byte, AllocationTableEntry>(entry)[0];
	}

	private static int EntryIndexToBlock(int entryIndex)
	{
		return entryIndex - 1;
	}

	private static int BlockToEntryIndex(int blockIndex)
	{
		return blockIndex + 1;
	}
}
