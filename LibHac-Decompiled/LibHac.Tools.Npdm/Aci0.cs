using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Tools.Npdm;

public class Aci0
{
	public string Magic;

	[field: CompilerGenerated]
	public long TitleId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int FsVersion
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ulong FsPermissionsBitmask
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ServiceAccessControl ServiceAccess
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public KernelAccessControl KernelAccess
	{
		[CompilerGenerated]
		get;
	}

	public Aci0(Stream stream, int offset)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		stream.Seek((long)offset, (SeekOrigin)0);
		BinaryReader val = new BinaryReader(stream);
		Magic = val.ReadAscii(4);
		if (Magic != "ACI0")
		{
			throw new global::System.Exception("ACI0 Stream doesn't contain ACI0 section!");
		}
		stream.Seek(12L, (SeekOrigin)1);
		TitleId = val.ReadInt64();
		stream.Seek(8L, (SeekOrigin)1);
		int num = val.ReadInt32();
		int num2 = val.ReadInt32();
		int num3 = val.ReadInt32();
		int num4 = val.ReadInt32();
		int num5 = val.ReadInt32();
		int num6 = val.ReadInt32();
		if (num2 > 0)
		{
			FsAccessHeader fsAccessHeader = new FsAccessHeader(stream, offset + num);
			FsVersion = fsAccessHeader.Version;
			FsPermissionsBitmask = fsAccessHeader.PermissionsBitmask;
		}
		if (num4 > 0)
		{
			ServiceAccess = new ServiceAccessControl(stream, offset + num3, num4);
		}
		if (num6 > 0)
		{
			KernelAccess = new KernelAccessControl(stream, offset + num5, num6);
		}
	}
}
