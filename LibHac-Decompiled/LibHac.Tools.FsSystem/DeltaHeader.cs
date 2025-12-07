using System.Runtime.CompilerServices;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem;

public class DeltaHeader
{
	[field: CompilerGenerated]
	public string Magic
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long OriginalSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long NewSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long HeaderSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long BodySize
	{
		[CompilerGenerated]
		get;
	}

	public DeltaHeader(IFile header)
	{
		FileReader fileReader = new FileReader(header);
		Magic = fileReader.ReadAscii(4);
		OriginalSize = fileReader.ReadInt64(8L);
		NewSize = fileReader.ReadInt64();
		HeaderSize = fileReader.ReadInt64();
		BodySize = fileReader.ReadInt64();
	}
}
