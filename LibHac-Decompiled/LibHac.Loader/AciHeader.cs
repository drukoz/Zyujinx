using LibHac.Common.FixedArrays;
using LibHac.Ncm;

namespace LibHac.Loader;

public struct AciHeader
{
	public static readonly uint MagicValue = 810107713u;

	public uint Magic;

	public Array12<byte> Reserved04;

	public ProgramId ProgramId;

	public Array8<byte> Reserved18;

	public int FsAccessControlOffset;

	public int FsAccessControlSize;

	public int ServiceAccessControlOffset;

	public int ServiceAccessControlSize;

	public int KernelCapabilityOffset;

	public int KernelCapabilitySize;

	public Array8<byte> Reserved38;
}
