using System;

namespace LibHac.Tools.Es;

[Flags]
public enum PropertyFlags
{
	PreInstall = 1,
	SharedTitle = 2,
	AllowAllContent = 4
}
