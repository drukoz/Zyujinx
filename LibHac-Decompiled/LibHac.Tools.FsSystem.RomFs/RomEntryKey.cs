using System;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.RomFs;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
internal ref struct RomEntryKey
{
	public global::System.ReadOnlySpan<byte> Name;

	public int Parent;

	public RomEntryKey(global::System.ReadOnlySpan<byte> name, int parent)
	{
		Name = name;
		Parent = parent;
	}

	public uint GetRomHashCode()
	{
		return GetRomHashCode(Parent, Name);
	}

	public unsafe static uint GetRomHashCode(int parent, global::System.ReadOnlySpan<byte> name)
	{
		uint num = 0x75BCD15u ^ (uint)parent;
		global::System.ReadOnlySpan<byte> readOnlySpan = name;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			num = *(byte*)readOnlySpan[i] ^ ((num << 27) | (num >> 5));
		}
		return num;
	}
}
