using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace LibHac.Crypto.Impl;

public struct AesCbcModeNi
{
	private AesCoreNi _aesCore;

	public Vector128<byte> Iv;

	public void Initialize(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool isDecrypting)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		_aesCore.Initialize(key, isDecrypting);
		Iv = global::System.Runtime.CompilerServices.Unsafe.ReadUnaligned<Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(iv));
	}

	public int Encrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Min(input.Length, output.Length) >> 4;
		ref Vector128<byte> reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(input));
		ref Vector128<byte> reference2 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(output));
		Vector128<byte> val = Iv;
		for (int i = 0; i < num; i++)
		{
			val = (reference2 = _aesCore.EncryptBlock(Sse2.Xor(val, reference)));
			reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 1);
			reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 1);
		}
		Iv = val;
		return Math.Min(input.Length, output.Length) & -16;
	}

	public int Decrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Min(input.Length, output.Length) >> 4;
		ref Vector128<byte> reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(input));
		ref Vector128<byte> reference2 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(output));
		Vector128<byte> val = Iv;
		while (num > 7)
		{
			Vector128<byte> val2 = global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 0);
			Vector128<byte> val3 = global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 1);
			Vector128<byte> val4 = global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 2);
			Vector128<byte> val5 = global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 3);
			Vector128<byte> val6 = global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 4);
			Vector128<byte> val7 = global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 5);
			Vector128<byte> val8 = global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 6);
			Vector128<byte> val9 = global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 7);
			_aesCore.DecryptBlocks8(val2, val3, val4, val5, val6, val7, val8, val9, out var @out, out var out2, out var out3, out var out4, out var out5, out var out6, out var out7, out var out8);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 0) = Sse2.Xor(val, @out);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 1) = Sse2.Xor(val2, out2);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 2) = Sse2.Xor(val3, out3);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 3) = Sse2.Xor(val4, out4);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 4) = Sse2.Xor(val5, out5);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 5) = Sse2.Xor(val6, out6);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 6) = Sse2.Xor(val7, out7);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 7) = Sse2.Xor(val8, out8);
			val = val9;
			reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 8);
			reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 8);
			num -= 8;
		}
		while (num > 0)
		{
			Vector128<byte> val10 = reference;
			Vector128<byte> val11 = _aesCore.DecryptBlock(val10);
			reference2 = Sse2.Xor(val11, val);
			val = val10;
			reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 1);
			reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 1);
			num--;
		}
		Iv = val;
		return Math.Min(input.Length, output.Length) & -16;
	}
}
