using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class ExtraData
{
	[field: CompilerGenerated]
	public ulong TitleId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public Guid UserId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ulong SaveId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public SaveDataType Type
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ulong SaveOwnerId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long Timestamp
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long Field50
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public uint Field54
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long DataSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long JournalSize
	{
		[CompilerGenerated]
		get;
	}

	public ExtraData(BinaryReader reader)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		TitleId = reader.ReadUInt64();
		UserId = ToGuid(reader.ReadBytes(16));
		SaveId = reader.ReadUInt64();
		Type = (SaveDataType)reader.ReadByte();
		Stream baseStream = reader.BaseStream;
		baseStream.Position += 31;
		SaveOwnerId = reader.ReadUInt64();
		Timestamp = reader.ReadInt64();
		Field50 = reader.ReadUInt32();
		Field54 = reader.ReadUInt32();
		DataSize = reader.ReadInt64();
		JournalSize = reader.ReadInt64();
	}

	private static Guid ToGuid(byte[] bytes)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		byte[] array = new byte[16];
		global::System.Array.Copy((global::System.Array)bytes, (global::System.Array)array, 16);
		global::System.Array.Reverse<byte>(array, 10, 6);
		return new Guid(array);
	}
}
