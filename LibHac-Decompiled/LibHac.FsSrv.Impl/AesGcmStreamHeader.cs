using LibHac.Common.FixedArrays;

namespace LibHac.FsSrv.Impl;

public struct AesGcmStreamHeader
{
	public uint Signature;

	public short Version;

	public short KeyGeneration;

	public Array8<byte> Field8;

	public Array16<byte> Iv;
}
