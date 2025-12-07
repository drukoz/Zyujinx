using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct SaveDataMetaInfo
{
	public int Size;

	public SaveDataMetaType Type;

	public Array11<byte> Reserved;
}
