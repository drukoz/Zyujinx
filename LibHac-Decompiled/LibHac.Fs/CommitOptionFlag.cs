using System;

namespace LibHac.Fs;

[Flags]
public enum CommitOptionFlag
{
	None = 0,
	ClearRestoreFlag = 1,
	SetRestoreFlag = 2
}
