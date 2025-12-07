using System.IO;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.Ncm;

public class FragmentMapEntry
{
	[field: CompilerGenerated]
	public short ContentIndex
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public short FragmentIndex
	{
		[CompilerGenerated]
		get;
	}

	public FragmentMapEntry(BinaryReader reader)
	{
		ContentIndex = reader.ReadInt16();
		FragmentIndex = reader.ReadInt16();
	}
}
