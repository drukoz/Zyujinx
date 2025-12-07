using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.Npdm;

public class FsAccessHeader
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

	public FsAccessHeader(Stream stream, int offset)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		stream.Seek((long)offset, (SeekOrigin)0);
		BinaryReader val = new BinaryReader(stream);
		Version = val.ReadInt32();
		PermissionsBitmask = val.ReadUInt64();
		if (val.ReadInt32() != 28)
		{
			throw new global::System.Exception("FsAccessHeader is corrupted!");
		}
		val.ReadInt32();
		if (val.ReadInt32() != 28)
		{
			throw new NotImplementedException("ContentOwnerId section is not implemented!");
		}
	}
}
