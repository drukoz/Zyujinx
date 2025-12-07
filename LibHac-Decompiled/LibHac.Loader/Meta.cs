using LibHac.Common.FixedArrays;

namespace LibHac.Loader;

public struct Meta
{
	public static readonly uint MagicValue = 1096041805u;

	public uint Magic;

	public int SignatureKeyGeneration;

	public Array4<byte> Reserved08;

	public byte Flags;

	public byte Reserved0D;

	public byte MainThreadPriority;

	public byte DefaultCpuId;

	public Array4<byte> Reserved10;

	public uint SystemResourceSize;

	public uint Version;

	public uint MainThreadStackSize;

	public Array16<byte> ProgramName;

	public Array16<byte> ProductCode;

	public Array48<byte> Reserved40;

	public int AciOffset;

	public int AciSize;

	public int AcidOffset;

	public int AcidSize;
}
