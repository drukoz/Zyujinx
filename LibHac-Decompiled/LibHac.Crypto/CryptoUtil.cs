using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Crypto;

internal static class CryptoUtil
{
	public static bool IsSameBytes(global::System.ReadOnlySpan<byte> buffer1, global::System.ReadOnlySpan<byte> buffer2, int length)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (buffer1.Length < (uint)length || buffer2.Length < (uint)length)
		{
			throw new ArgumentOutOfRangeException("length");
		}
		return IsSameBytes(ref MemoryMarshal.GetReference<byte>(buffer1), ref MemoryMarshal.GetReference<byte>(buffer2), length);
	}

	[MethodImpl(256)]
	private static bool IsSameBytes(ref byte p1, ref byte p2, int length)
	{
		int num = 0;
		for (int i = 0; i < length; i++)
		{
			num |= global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref p1, i) ^ global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref p2, i);
		}
		return num == 0;
	}
}
