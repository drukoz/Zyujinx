using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct CardHeaderEncryptedData
{
	public Array2<uint> FwVersion;

	public uint AccCtrl1;

	public uint Wait1TimeRead;

	public uint Wait2TimeRead;

	public uint Wait1TimeWrite;

	public uint Wait2TimeWrite;

	public uint FwMode;

	public uint CupVersion;

	public byte CompatibilityType;

	public byte Reserved25;

	public byte Reserved26;

	public byte Reserved27;

	public Array8<byte> UppHash;

	public ulong CupId;

	public Array56<byte> Reserved38;
}
