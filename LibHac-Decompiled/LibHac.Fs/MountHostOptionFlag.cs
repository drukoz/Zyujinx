using System;

namespace LibHac.Fs;

[Flags]
public enum MountHostOptionFlag
{
	None = 0,
	PseudoCaseSensitive = 1
}
