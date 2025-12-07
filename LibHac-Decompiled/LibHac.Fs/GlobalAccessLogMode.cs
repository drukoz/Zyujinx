using System;

namespace LibHac.Fs;

[Flags]
public enum GlobalAccessLogMode
{
	None = 0,
	Log = 1,
	SdCard = 2,
	All = 3
}
