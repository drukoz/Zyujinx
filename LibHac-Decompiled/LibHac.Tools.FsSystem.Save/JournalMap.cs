using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.Save;

public class JournalMap
{
	private const int MapEntryLength = 8;

	[field: CompilerGenerated]
	public JournalMapHeader Header
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private JournalMapEntry[] Entries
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
	private IStorage MapStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage ModifiedPhysicalBlocks
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage ModifiedVirtualBlocks
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage FreeBlocks
	{
		[CompilerGenerated]
		get;
	}

	public JournalMap(IStorage header, JournalMapParams mapInfo)
	{
		HeaderStorage = header;
		MapStorage = mapInfo.MapStorage;
		ModifiedPhysicalBlocks = mapInfo.PhysicalBlockBitmap;
		ModifiedVirtualBlocks = mapInfo.VirtualBlockBitmap;
		FreeBlocks = mapInfo.FreeBlockBitmap;
		Header = new JournalMapHeader(HeaderStorage);
		Entries = ReadMapEntries(MapStorage, Header.MainDataBlockCount);
	}

	public int GetPhysicalBlock(int virtualBlock)
	{
		return Entries[virtualBlock].PhysicalIndex;
	}

	private static JournalMapEntry[] ReadMapEntries(IStorage mapTable, int count)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Expected O, but got Unknown
		BinaryReader val = new BinaryReader(mapTable.AsStream());
		JournalMapEntry[] array = new JournalMapEntry[count];
		for (int i = 0; i < count; i++)
		{
			JournalMapEntry journalMapEntry = new JournalMapEntry
			{
				VirtualIndex = i,
				PhysicalIndex = (val.ReadInt32() & 0x7FFFFFFF)
			};
			array[i] = journalMapEntry;
			Stream baseStream = val.BaseStream;
			baseStream.Position += 4;
		}
		return array;
	}

	public IStorage GetMapStorage()
	{
		return MapStorage;
	}

	public IStorage GetHeaderStorage()
	{
		return HeaderStorage;
	}

	public IStorage GetModifiedPhysicalBlocksStorage()
	{
		return ModifiedPhysicalBlocks;
	}

	public IStorage GetModifiedVirtualBlocksStorage()
	{
		return ModifiedVirtualBlocks;
	}

	public IStorage GetFreeBlocksStorage()
	{
		return FreeBlocks;
	}

	public void FsTrim()
	{
		int mainDataBlockCount = Header.MainDataBlockCount;
		int value = mainDataBlockCount + Header.JournalBlockCount;
		int num = mainDataBlockCount * 8;
		int num2 = Alignment.AlignUp<int>(value, 32uL) / 8;
		int num3 = Alignment.AlignUp<int>(mainDataBlockCount, 32uL) / 8;
		MapStorage.Slice(num).Fill(0);
		FreeBlocks.Slice(num2).Fill(0);
		ModifiedPhysicalBlocks.Slice(num2).Fill(0);
		ModifiedVirtualBlocks.Slice(num3).Fill(0);
	}
}
