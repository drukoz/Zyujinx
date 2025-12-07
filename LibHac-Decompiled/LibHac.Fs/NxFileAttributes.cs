using System;

namespace LibHac.Fs;

[Flags]
public enum NxFileAttributes : byte
{
	None = 0,
	Directory = 1,
	Archive = 2
}
