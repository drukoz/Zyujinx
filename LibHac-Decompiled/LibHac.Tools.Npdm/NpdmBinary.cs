using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.Keys;

namespace LibHac.Tools.Npdm;

public class NpdmBinary
{
	public string Magic;

	[field: CompilerGenerated]
	public bool Is64Bits
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int AddressSpaceWidth
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte MainThreadPriority
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte DefaultCpuId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int SystemResourceSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int ProcessCategory
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int MainEntrypointStackSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public string TitleName
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte[] ProductCode
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public Aci0 Aci0
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public Acid AciD
	{
		[CompilerGenerated]
		get;
	}

	public NpdmBinary(Stream stream)
		: this(stream, null)
	{
	}

	public NpdmBinary(Stream stream, KeySet keySet)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected O, but got Unknown
		BinaryReader val = new BinaryReader(stream);
		Magic = val.ReadAscii(4);
		if (Magic != "META")
		{
			throw new global::System.Exception("NPDM Stream doesn't contain NPDM file!");
		}
		val.ReadInt64();
		byte b = val.ReadByte();
		Is64Bits = (b & 1) != 0;
		AddressSpaceWidth = (b >> 1) & 7;
		val.ReadByte();
		MainThreadPriority = val.ReadByte();
		DefaultCpuId = val.ReadByte();
		val.ReadInt32();
		SystemResourceSize = BinaryPrimitives.ReverseEndianness(val.ReadInt32());
		ProcessCategory = BinaryPrimitives.ReverseEndianness(val.ReadInt32());
		MainEntrypointStackSize = val.ReadInt32();
		TitleName = val.ReadUtf8(16).Trim('\0');
		ProductCode = val.ReadBytes(16);
		stream.Seek(48L, (SeekOrigin)1);
		int offset = val.ReadInt32();
		val.ReadInt32();
		int offset2 = val.ReadInt32();
		val.ReadInt32();
		Aci0 = new Aci0(stream, offset);
		AciD = new Acid(stream, offset2, keySet);
	}
}
