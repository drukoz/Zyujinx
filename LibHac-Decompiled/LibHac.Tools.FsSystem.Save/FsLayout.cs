using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class FsLayout
{
	[field: CompilerGenerated]
	public string Magic
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public uint Version
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] Hash
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FileMapEntryOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FileMapEntrySize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long MetaMapEntryOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long MetaMapEntrySize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FileMapDataOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FileMapDataSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexL1OffsetA
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexL1OffsetB
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexL1Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexDataOffsetA
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexDataOffsetB
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexDataSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalDataOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalDataSizeA
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalDataSizeB
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexMasterOffsetA
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexMasterOffsetB
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexMasterSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long IvfcMasterHashOffsetA
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long IvfcMasterHashOffsetB
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long IvfcMasterHashSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalMapTableOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalMapTableSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalPhysicalBitmapOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalPhysicalBitmapSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalVirtualBitmapOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalVirtualBitmapSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalFreeBitmapOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long JournalFreeBitmapSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long IvfcL1Offset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long IvfcL1Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long IvfcL2Offset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long IvfcL2Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long IvfcL3Offset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long IvfcL3Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FatOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FatSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long DuplexIndex
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FatIvfcMasterHashA
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FatIvfcMasterHashB
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FatIvfcL1Offset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FatIvfcL1Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FatIvfcL2Offset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long FatIvfcL2Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public FsLayout(IStorage storage)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected O, but got Unknown
		BinaryReader val = new BinaryReader(storage.AsStream());
		Magic = val.ReadAscii(4);
		Version = val.ReadUInt32();
		Hash = val.ReadBytes(32);
		FileMapEntryOffset = val.ReadInt64();
		FileMapEntrySize = val.ReadInt64();
		MetaMapEntryOffset = val.ReadInt64();
		MetaMapEntrySize = val.ReadInt64();
		FileMapDataOffset = val.ReadInt64();
		FileMapDataSize = val.ReadInt64();
		DuplexL1OffsetA = val.ReadInt64();
		DuplexL1OffsetB = val.ReadInt64();
		DuplexL1Size = val.ReadInt64();
		DuplexDataOffsetA = val.ReadInt64();
		DuplexDataOffsetB = val.ReadInt64();
		DuplexDataSize = val.ReadInt64();
		JournalDataOffset = val.ReadInt64();
		JournalDataSizeA = val.ReadInt64();
		JournalDataSizeB = val.ReadInt64();
		JournalSize = val.ReadInt64();
		DuplexMasterOffsetA = val.ReadInt64();
		DuplexMasterOffsetB = val.ReadInt64();
		DuplexMasterSize = val.ReadInt64();
		IvfcMasterHashOffsetA = val.ReadInt64();
		IvfcMasterHashOffsetB = val.ReadInt64();
		IvfcMasterHashSize = val.ReadInt64();
		JournalMapTableOffset = val.ReadInt64();
		JournalMapTableSize = val.ReadInt64();
		JournalPhysicalBitmapOffset = val.ReadInt64();
		JournalPhysicalBitmapSize = val.ReadInt64();
		JournalVirtualBitmapOffset = val.ReadInt64();
		JournalVirtualBitmapSize = val.ReadInt64();
		JournalFreeBitmapOffset = val.ReadInt64();
		JournalFreeBitmapSize = val.ReadInt64();
		IvfcL1Offset = val.ReadInt64();
		IvfcL1Size = val.ReadInt64();
		IvfcL2Offset = val.ReadInt64();
		IvfcL2Size = val.ReadInt64();
		IvfcL3Offset = val.ReadInt64();
		IvfcL3Size = val.ReadInt64();
		FatOffset = val.ReadInt64();
		FatSize = val.ReadInt64();
		DuplexIndex = val.ReadByte();
		Stream baseStream = val.BaseStream;
		baseStream.Position += 7;
		FatIvfcMasterHashA = val.ReadInt64();
		FatIvfcMasterHashB = val.ReadInt64();
		FatIvfcL1Offset = val.ReadInt64();
		FatIvfcL1Size = val.ReadInt64();
		FatIvfcL2Offset = val.ReadInt64();
		FatIvfcL2Size = val.ReadInt64();
	}
}
