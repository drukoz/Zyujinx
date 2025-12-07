using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;

namespace LibHac.Tools.Fs;

public class XciPartition : Sha256PartitionFileSystem
{
	[field: CompilerGenerated]
	public long Offset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}

	[field: CompilerGenerated]
	public Validity HashValidity
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public XciPartition(IStorage storage)
	{
		Initialize(storage).ThrowIfFailure();
	}
}
