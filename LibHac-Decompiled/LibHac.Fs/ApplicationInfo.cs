using LibHac.Common.FixedArrays;
using LibHac.Ncm;

namespace LibHac.Fs;

public struct ApplicationInfo
{
	public LibHac.Ncm.ApplicationId ApplicationId;

	public uint Version;

	public byte LaunchType;

	public bool IsMultiProgram;

	public Array18<byte> Reserved;
}
