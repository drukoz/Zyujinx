using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.FsSystem;

[StructLayout(2)]
public struct NcaAesCtrUpperIv
{
	[FieldOffset(0)]
	public ulong Value;

	[FieldOffset(0)]
	public uint Generation;

	[FieldOffset(4)]
	public uint SecureValue;

	internal NcaAesCtrUpperIv(ulong value)
	{
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<uint>(ref Generation);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<uint>(ref SecureValue);
		Value = value;
	}
}
