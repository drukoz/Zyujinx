using System.IO;
using LibHac.Common;

namespace LibHac.Tools.FsSystem;

public class IvfcLevelHeader
{
	public long Offset;

	public long Size;

	public int BlockSizePower;

	public uint Reserved;

	public Validity HashValidity;

	public IvfcLevelHeader()
	{
	}

	public IvfcLevelHeader(BinaryReader reader)
	{
		Offset = reader.ReadInt64();
		Size = reader.ReadInt64();
		BlockSizePower = reader.ReadInt32();
		Reserved = reader.ReadUInt32();
	}
}
