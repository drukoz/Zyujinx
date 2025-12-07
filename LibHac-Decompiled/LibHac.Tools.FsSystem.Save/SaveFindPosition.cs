using System.Runtime.InteropServices;

namespace LibHac.Tools.FsSystem.Save;

/// <summary>
/// Represents the current position when enumerating a directory's contents.
/// </summary>
[StructLayout(0, Pack = 1, Size = 20)]
public struct SaveFindPosition
{
	/// <summary>The ID of the next directory to be enumerated.</summary>
	public int NextDirectory;

	/// <summary>The ID of the next file to be enumerated.</summary>
	public int NextFile;
}
