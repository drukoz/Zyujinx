using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct CardHeader
{
	public uint Magic;

	public uint RomAreaStartPage;

	public uint BackupAreaStartPage;

	public byte KeyIndex;

	public byte RomSize;

	public byte Version;

	public byte Flags;

	public Array8<byte> PackageId;

	public uint ValidDataEndPage;

	public Array4<byte> Reserved11C;

	public Array16<byte> Iv;

	public long PartitionFsHeaderAddress;

	public long PartitionFsHeaderSize;

	public Array32<byte> PartitionFsHeaderHash;

	public Array32<byte> InitialDataHash;

	public uint SelSec;

	public uint SelT1Key;

	public uint SelKey;

	public uint LimAreaPage;

	public CardHeaderEncryptedData EncryptedData;

	public static uint HeaderMagic => 1145128264u;

	public KekIndex KekIndex => (KekIndex)(KeyIndex & 0xFu);

	public byte TitleKeyDecIndex => (byte)(KeyIndex >> 4);
}
