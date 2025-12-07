using System;

namespace LibHac.Tools.FsSystem;

[Flags]
public enum SearchOptions
{
	Default = 0,
	RecurseSubdirectories = 1,
	CaseInsensitive = 2
}
