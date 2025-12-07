using System;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Specifies which types of entries are returned when enumerating an <see cref="T:LibHac.Fs.Fsa.IDirectory" />.
/// </summary>
[Flags]
public enum OpenDirectoryMode
{
	Directory = 1,
	File = 2,
	NoFileSize = -2147483648,
	All = 3
}
