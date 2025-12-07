using System;

namespace LibHac.Fs;

/// <summary>
/// Specifies which operations are available on an <see cref="T:LibHac.Fs.Fsa.IFile" />.
/// </summary>
[Flags]
public enum OpenMode
{
	Read = 1,
	Write = 2,
	AllowAppend = 4,
	ReadWrite = 3,
	All = 7
}
