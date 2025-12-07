using System;

namespace LibHac.Fs.Impl;

[Flags]
public enum AccessLogTarget
{
	None = 0,
	Application = 1,
	System = 2,
	All = 3
}
