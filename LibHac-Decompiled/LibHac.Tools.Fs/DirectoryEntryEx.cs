using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Tools.FsSystem;

namespace LibHac.Tools.Fs;

public class DirectoryEntryEx
{
	[field: CompilerGenerated]
	public string Name
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public string FullPath
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public NxFileAttributes Attributes
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public DirectoryEntryType Type
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public DirectoryEntryEx(string name, string fullPath, DirectoryEntryType type, long size)
	{
		Name = name;
		FullPath = PathTools.Normalize(fullPath);
		Type = type;
		Size = size;
	}
}
