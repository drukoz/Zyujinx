using LibHac.Common.FixedArrays;

namespace LibHac.Fs.Fsa;

public struct FileSystemAttribute
{
	public bool DirectoryNameLengthMaxHasValue;

	public bool FileNameLengthMaxHasValue;

	public bool DirectoryPathLengthMaxHasValue;

	public bool FilePathLengthMaxHasValue;

	public bool Utf16CreateDirectoryPathLengthMaxHasValue;

	public bool Utf16DeleteDirectoryPathLengthMaxHasValue;

	public bool Utf16RenameSourceDirectoryPathLengthMaxHasValue;

	public bool Utf16RenameDestinationDirectoryPathLengthMaxHasValue;

	public bool Utf16OpenDirectoryPathLengthMaxHasValue;

	public bool Utf16DirectoryNameLengthMaxHasValue;

	public bool Utf16FileNameLengthMaxHasValue;

	public bool Utf16DirectoryPathLengthMaxHasValue;

	public bool Utf16FilePathLengthMaxHasValue;

	public Array27<byte> Reserved1;

	public int DirectoryNameLengthMax;

	public int FileNameLengthMax;

	public int DirectoryPathLengthMax;

	public int FilePathLengthMax;

	public int Utf16CreateDirectoryPathLengthMax;

	public int Utf16DeleteDirectoryPathLengthMax;

	public int Utf16RenameSourceDirectoryPathLengthMax;

	public int Utf16RenameDestinationDirectoryPathLengthMax;

	public int Utf16OpenDirectoryPathLengthMax;

	public int Utf16DirectoryNameLengthMax;

	public int Utf16FileNameLengthMax;

	public int Utf16DirectoryPathLengthMax;

	public int Utf16FilePathLengthMax;

	public Array100<byte> Reserved2;
}
