using System;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.Save;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
internal ref struct SaveEntryKey
{
	public global::System.ReadOnlySpan<byte> Name;

	public int Parent;

	public SaveEntryKey(global::System.ReadOnlySpan<byte> name, int parent)
	{
		Name = name;
		Parent = parent;
	}
}
