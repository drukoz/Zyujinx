using System.Runtime.CompilerServices;
using LibHac.Common.FixedArrays;

namespace LibHac.FsSystem;

public struct NcaPatchInfo
{
	public long IndirectOffset;

	public long IndirectSize;

	public Array16<byte> IndirectHeader;

	public long AesCtrExOffset;

	public long AesCtrExSize;

	public Array16<byte> AesCtrExHeader;

	public readonly bool HasIndirectTable()
	{
		return global::System.Runtime.CompilerServices.Unsafe.As<Array16<byte>, uint>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<Array16<byte>>(ref IndirectHeader)) == 1381256002;
	}

	public readonly bool HasAesCtrExTable()
	{
		return global::System.Runtime.CompilerServices.Unsafe.As<Array16<byte>, uint>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<Array16<byte>>(ref AesCtrExHeader)) == 1381256002;
	}
}
