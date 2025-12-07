using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

/// <summary>
/// Information for creating an <see cref="T:LibHac.Tools.FsSystem.IntegrityVerificationStorage" />
/// </summary>
public class IntegrityVerificationInfo
{
	[field: CompilerGenerated]
	public IStorage Data
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int BlockSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] Salt
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public IntegrityStorageType Type
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
