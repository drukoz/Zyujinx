using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using LibHac.Common;

namespace LibHac.Crypto.Impl;

public struct AesCtrModeNi
{
	private AesCoreNi _aesCore;

	public Vector128<byte> Iv;

	public void Initialize(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		_aesCore.Initialize(key, isDecrypting: false);
		Iv = global::System.Runtime.CompilerServices.Unsafe.ReadUnaligned<Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(iv));
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02de: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0304: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Min(input.Length, output.Length);
		int num2 = num;
		int num3 = num2 >> 4;
		ref Vector128<byte> reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(input));
		ref Vector128<byte> reference2 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(output));
		Vector128<byte> val = Vector128.AsByte<ulong>(Vector128.Create(506097522914230528uL, 579005069656919567uL));
		Vector128<ulong> val2 = Vector128.Create(0uL, 1uL);
		Vector128<byte> val3 = Iv;
		Vector128<ulong> val4 = Vector128.AsUInt64<byte>(Ssse3.Shuffle(val3, val));
		while (num2 >= 128)
		{
			Vector128<byte> @out = val3;
			val4 = Sse2.Add(val4, val2);
			Vector128<byte> out2 = Ssse3.Shuffle(Vector128.AsByte<ulong>(val4), val);
			val4 = Sse2.Add(val4, val2);
			Vector128<byte> out3 = Ssse3.Shuffle(Vector128.AsByte<ulong>(val4), val);
			val4 = Sse2.Add(val4, val2);
			Vector128<byte> out4 = Ssse3.Shuffle(Vector128.AsByte<ulong>(val4), val);
			val4 = Sse2.Add(val4, val2);
			Vector128<byte> out5 = Ssse3.Shuffle(Vector128.AsByte<ulong>(val4), val);
			val4 = Sse2.Add(val4, val2);
			Vector128<byte> out6 = Ssse3.Shuffle(Vector128.AsByte<ulong>(val4), val);
			val4 = Sse2.Add(val4, val2);
			Vector128<byte> out7 = Ssse3.Shuffle(Vector128.AsByte<ulong>(val4), val);
			val4 = Sse2.Add(val4, val2);
			Vector128<byte> out8 = Ssse3.Shuffle(Vector128.AsByte<ulong>(val4), val);
			_aesCore.EncryptBlocks8(@out, out2, out3, out4, out5, out6, out7, out8, out @out, out out2, out out3, out out4, out out5, out out6, out out7, out out8);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 0) = Sse2.Xor(global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 0), @out);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 1) = Sse2.Xor(global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 1), out2);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 2) = Sse2.Xor(global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 2), out3);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 3) = Sse2.Xor(global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 3), out4);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 4) = Sse2.Xor(global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 4), out5);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 5) = Sse2.Xor(global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 5), out6);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 6) = Sse2.Xor(global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 6), out7);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 7) = Sse2.Xor(global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 7), out8);
			val4 = Sse2.Add(val4, val2);
			val3 = Ssse3.Shuffle(Vector128.AsByte<ulong>(val4), val);
			reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 8);
			reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 8);
			num2 -= 128;
		}
		while (num2 >= 16)
		{
			Vector128<byte> val5 = _aesCore.EncryptBlock(val3);
			reference2 = Sse2.Xor(reference, val5);
			val4 = Sse2.Add(val4, val2);
			val3 = Ssse3.Shuffle(Vector128.AsByte<ulong>(val4), val);
			reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 1);
			reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 1);
			num2 -= 16;
		}
		Iv = val3;
		if (num2 != 0)
		{
			EncryptCtrPartialBlock(input.Slice(num3 * 16), output.Slice(num3 * 16));
		}
		return num;
	}

	private void EncryptCtrPartialBlock(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		global::System.Span<byte> span = stackalloc byte[16];
		global::System.Runtime.CompilerServices.Unsafe.WriteUnaligned<Vector128<byte>>(ref span[0], Iv);
		_aesCore.Encrypt(global::System.Span<byte>.op_Implicit(span), span);
		input.CopyTo(output);
		Utilities.XorArrays(output, global::System.Span<byte>.op_Implicit(span));
		for (int i = 0; i < span.Length; i++)
		{
			if (++span[i] != 0)
			{
				break;
			}
		}
		global::System.Runtime.CompilerServices.Unsafe.ReadUnaligned<Vector128<byte>>(ref span[0]);
	}
}
