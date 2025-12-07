using System;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Optional file creation flags.
/// </summary>
[Flags]
public enum CreateFileOptions
{
	None = 0,
	/// <summary>
	/// On a <see cref="T:LibHac.FsSystem.ConcatenationFileSystem" />, creates a concatenation file.
	/// </summary>
	CreateConcatenationFile = 1
}
