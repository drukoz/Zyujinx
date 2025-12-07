using System;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.RomFs;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
internal ref struct RomKeyValuePair<T> where T : unmanaged
{
	public RomEntryKey Key;

	public int Offset;

	public T Value;
}
