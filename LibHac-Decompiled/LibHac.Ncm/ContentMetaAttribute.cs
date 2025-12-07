using System;

namespace LibHac.Ncm;

[Flags]
public enum ContentMetaAttribute : byte
{
	None = 0,
	IncludesExFatDriver = 1,
	Rebootless = 2,
	Compacted = 4
}
