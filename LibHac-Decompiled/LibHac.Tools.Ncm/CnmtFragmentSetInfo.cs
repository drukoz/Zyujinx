using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Ncm;

namespace LibHac.Tools.Ncm;

public class CnmtFragmentSetInfo
{
	[field: CompilerGenerated]
	public byte[] NcaIdOld
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte[] NcaIdNew
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long SizeOld
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long SizeNew
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public short FragmentCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ContentType Type
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public UpdateType DeltaType
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int FragmentSetInfoField30
	{
		[CompilerGenerated]
		get;
	}

	public CnmtFragmentSetInfo(BinaryReader reader)
	{
		NcaIdOld = reader.ReadBytes(16);
		NcaIdNew = reader.ReadBytes(16);
		SizeOld = reader.ReadUInt32();
		SizeOld |= (long)((ulong)reader.ReadUInt16() << 32);
		SizeNew |= (long)((ulong)reader.ReadUInt16() << 32);
		SizeNew = reader.ReadUInt32();
		FragmentCount = reader.ReadInt16();
		Type = (ContentType)reader.ReadByte();
		DeltaType = (UpdateType)reader.ReadByte();
		FragmentSetInfoField30 = reader.ReadInt32();
	}
}
