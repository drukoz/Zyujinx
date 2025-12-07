using System.IO;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.Npdm;

public class FsAccessControl
{
	[field: CompilerGenerated]
	public int Version
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ulong PermissionsBitmask
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Unknown1
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Unknown2
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Unknown3
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Unknown4
	{
		[CompilerGenerated]
		get;
	}

	public FsAccessControl(Stream stream, int offset)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		stream.Seek((long)offset, (SeekOrigin)0);
		BinaryReader val = new BinaryReader(stream);
		Version = val.ReadInt32();
		PermissionsBitmask = val.ReadUInt64();
		Unknown1 = val.ReadInt32();
		Unknown2 = val.ReadInt32();
		Unknown3 = val.ReadInt32();
		Unknown4 = val.ReadInt32();
	}
}
