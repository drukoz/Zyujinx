using System.IO;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.Save;

public class DuplexInfo
{
	[field: CompilerGenerated]
	public long Offset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long Length
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int BlockSizePower
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int BlockSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public DuplexInfo()
	{
	}

	public DuplexInfo(BinaryReader reader)
	{
		Offset = reader.ReadInt64();
		Length = reader.ReadInt64();
		BlockSizePower = reader.ReadInt32();
		BlockSize = 1 << BlockSizePower;
	}
}
