using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class AllocationTableHeader
{
	[field: CompilerGenerated]
	public long BlockSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long AllocationTableOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int AllocationTableBlockCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long DataOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long DataBlockCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int DirectoryTableBlock
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int FileTableBlock
	{
		[CompilerGenerated]
		get;
	}

	public AllocationTableHeader(IStorage storage)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected O, but got Unknown
		BinaryReader val = new BinaryReader(storage.AsStream());
		BlockSize = val.ReadInt64();
		AllocationTableOffset = val.ReadInt64();
		AllocationTableBlockCount = val.ReadInt32();
		Stream baseStream = val.BaseStream;
		baseStream.Position += 4;
		DataOffset = val.ReadInt64();
		DataBlockCount = val.ReadInt32();
		Stream baseStream2 = val.BaseStream;
		baseStream2.Position += 4;
		DirectoryTableBlock = val.ReadInt32();
		FileTableBlock = val.ReadInt32();
	}
}
