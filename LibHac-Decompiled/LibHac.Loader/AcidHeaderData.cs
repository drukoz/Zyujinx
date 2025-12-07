using LibHac.Common.FixedArrays;
using LibHac.Ncm;

namespace LibHac.Loader;

public struct AcidHeaderData
{
	public static readonly uint MagicValue = 1145652033u;

	public Array256<byte> Signature;

	public Array256<byte> Modulus;

	public uint Magic;

	public int Size;

	public byte Version;

	public uint Flags;

	public ProgramId ProgramIdMin;

	public ProgramId ProgramIdMax;

	public int FsAccessControlOffset;

	public int FsAccessControlSize;

	public int ServiceAccessControlOffset;

	public int ServiceAccessControlSize;

	public int KernelCapabilityOffset;

	public int KernelCapabilitySize;

	public Array4<byte> Reserved238;
}
