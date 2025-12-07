using System.Runtime.CompilerServices;
using LibHac.Common.FixedArrays;

namespace LibHac.FsSystem;

public struct NcaSparseInfo
{
	public long MetaOffset;

	public long MetaSize;

	public Array16<byte> MetaHeader;

	public long PhysicalOffset;

	public ushort Generation;

	public Array6<byte> Reserved;

	public readonly uint GetGeneration()
	{
		return (uint)(Generation << 16);
	}

	public readonly long GetPhysicalSize()
	{
		return MetaOffset + MetaSize;
	}

	public readonly NcaAesCtrUpperIv MakeAesCtrUpperIv(NcaAesCtrUpperIv upperIv)
	{
		NcaAesCtrUpperIv result = upperIv;
		result.Generation = GetGeneration();
		return result;
	}

	public readonly bool HasSparseTable()
	{
		return global::System.Runtime.CompilerServices.Unsafe.As<Array16<byte>, uint>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<Array16<byte>>(ref MetaHeader)) == 1381256002;
	}
}
