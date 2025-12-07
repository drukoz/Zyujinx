using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using LibHac.Common;

namespace LibHac.Crypto.Impl;

public struct AesXtsModeNi
{
	private AesCoreNi _dataAesCore;

	private AesCoreNi _tweakAesCore;

	public Vector128<byte> Iv;

	public void Initialize(global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, bool decrypting)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		_dataAesCore.Initialize(key1, decrypting);
		_tweakAesCore.Initialize(key2, isDecrypting: false);
		Iv = global::System.Runtime.CompilerServices.Unsafe.ReadUnaligned<Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(iv));
	}

	public int Encrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0232: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0280: Unknown result type (might be due to invalid IL or missing references)
		//IL_0285: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Unknown result type (might be due to invalid IL or missing references)
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0293: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b6: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Min(input.Length, output.Length);
		int num2 = num >> 4;
		int num3 = num & 0xF;
		ref Vector128<byte> reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(input));
		ref Vector128<byte> reference2 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(output));
		Vector128<byte> mask = Vector128.AsByte<long>(Vector128.Create(135L, 1L));
		Vector128<byte> val = _tweakAesCore.EncryptBlock(Iv);
		while (num2 > 7)
		{
			Vector128<byte> @out = Sse2.Xor(val, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 0));
			Vector128<byte> val2 = Gf128Mul(val, mask);
			Vector128<byte> out2 = Sse2.Xor(val2, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 1));
			Vector128<byte> val3 = Gf128Mul(val2, mask);
			Vector128<byte> out3 = Sse2.Xor(val3, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 2));
			Vector128<byte> val4 = Gf128Mul(val3, mask);
			Vector128<byte> out4 = Sse2.Xor(val4, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 3));
			Vector128<byte> val5 = Gf128Mul(val4, mask);
			Vector128<byte> out5 = Sse2.Xor(val5, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 4));
			Vector128<byte> val6 = Gf128Mul(val5, mask);
			Vector128<byte> out6 = Sse2.Xor(val6, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 5));
			Vector128<byte> val7 = Gf128Mul(val6, mask);
			Vector128<byte> out7 = Sse2.Xor(val7, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 6));
			Vector128<byte> val8 = Gf128Mul(val7, mask);
			Vector128<byte> out8 = Sse2.Xor(val8, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 7));
			_dataAesCore.EncryptBlocks8(@out, out2, out3, out4, out5, out6, out7, out8, out @out, out out2, out out3, out out4, out out5, out out6, out out7, out out8);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 0) = Sse2.Xor(val, @out);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 1) = Sse2.Xor(val2, out2);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 2) = Sse2.Xor(val3, out3);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 3) = Sse2.Xor(val4, out4);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 4) = Sse2.Xor(val5, out5);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 5) = Sse2.Xor(val6, out6);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 6) = Sse2.Xor(val7, out7);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 7) = Sse2.Xor(val8, out8);
			val = Gf128Mul(val8, mask);
			reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 8);
			reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 8);
			num2 -= 8;
		}
		while (num2 > 0)
		{
			Vector128<byte> input2 = Sse2.Xor(reference, val);
			input2 = _dataAesCore.EncryptBlock(input2);
			reference2 = Sse2.Xor(input2, val);
			val = Gf128Mul(val, mask);
			reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 1);
			reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 1);
			num2--;
		}
		if (num3 != 0)
		{
			EncryptPartialFinalBlock(ref reference, ref reference2, val, num3);
		}
		return num;
	}

	public int Decrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_023d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0242: Unknown result type (might be due to invalid IL or missing references)
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_027a: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_0285: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_0293: Unknown result type (might be due to invalid IL or missing references)
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Min(input.Length, output.Length);
		int num2 = num >> 4;
		int num3 = num & 0xF;
		if (num3 != 0)
		{
			num2--;
		}
		ref Vector128<byte> reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(input));
		ref Vector128<byte> reference2 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Vector128<byte>>(ref MemoryMarshal.GetReference<byte>(output));
		Vector128<byte> mask = Vector128.AsByte<long>(Vector128.Create(135L, 1L));
		Vector128<byte> val = _tweakAesCore.EncryptBlock(Iv);
		while (num2 > 7)
		{
			Vector128<byte> @out = Sse2.Xor(val, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 0));
			Vector128<byte> val2 = Gf128Mul(val, mask);
			Vector128<byte> out2 = Sse2.Xor(val2, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 1));
			Vector128<byte> val3 = Gf128Mul(val2, mask);
			Vector128<byte> out3 = Sse2.Xor(val3, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 2));
			Vector128<byte> val4 = Gf128Mul(val3, mask);
			Vector128<byte> out4 = Sse2.Xor(val4, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 3));
			Vector128<byte> val5 = Gf128Mul(val4, mask);
			Vector128<byte> out5 = Sse2.Xor(val5, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 4));
			Vector128<byte> val6 = Gf128Mul(val5, mask);
			Vector128<byte> out6 = Sse2.Xor(val6, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 5));
			Vector128<byte> val7 = Gf128Mul(val6, mask);
			Vector128<byte> out7 = Sse2.Xor(val7, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 6));
			Vector128<byte> val8 = Gf128Mul(val7, mask);
			Vector128<byte> out8 = Sse2.Xor(val8, global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 7));
			_dataAesCore.DecryptBlocks8(@out, out2, out3, out4, out5, out6, out7, out8, out @out, out out2, out out3, out out4, out out5, out out6, out out7, out out8);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 0) = Sse2.Xor(val, @out);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 1) = Sse2.Xor(val2, out2);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 2) = Sse2.Xor(val3, out3);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 3) = Sse2.Xor(val4, out4);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 4) = Sse2.Xor(val5, out5);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 5) = Sse2.Xor(val6, out6);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 6) = Sse2.Xor(val7, out7);
			global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 7) = Sse2.Xor(val8, out8);
			val = Gf128Mul(val8, mask);
			reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 8);
			reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 8);
			num2 -= 8;
		}
		while (num2 > 0)
		{
			Vector128<byte> input2 = Sse2.Xor(reference, val);
			input2 = _dataAesCore.DecryptBlock(input2);
			reference2 = Sse2.Xor(input2, val);
			val = Gf128Mul(val, mask);
			reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference, 1);
			reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref reference2, 1);
			num2--;
		}
		if (num3 != 0)
		{
			DecryptPartialFinalBlock(ref reference, ref reference2, val, mask, num3);
		}
		return num;
	}

	private void DecryptPartialFinalBlock(ref Vector128<byte> input, ref Vector128<byte> output, Vector128<byte> tweak, Vector128<byte> mask, int finalBlockLength)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		Vector128<byte> val = Gf128Mul(tweak, mask);
		Vector128<byte> input2 = Sse2.Xor(input, val);
		input2 = _dataAesCore.DecryptBlock(input2);
		output = Sse2.Xor(input2, val);
		Buffer16 buffer = default(Buffer16);
		ref Buffer16 reference = ref global::System.Runtime.CompilerServices.Unsafe.As<Vector128<byte>, Buffer16>(ref output);
		Buffer16 buffer2 = global::System.Runtime.CompilerServices.Unsafe.As<Vector128<byte>, Buffer16>(ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref input, 1));
		ref Buffer16 reference2 = ref global::System.Runtime.CompilerServices.Unsafe.As<Vector128<byte>, Buffer16>(ref global::System.Runtime.CompilerServices.Unsafe.Add<Vector128<byte>>(ref output, 1));
		for (int i = 0; i < finalBlockLength; i++)
		{
			reference2[i] = reference[i];
			buffer[i] = buffer2[i];
		}
		for (int j = finalBlockLength; j < 16; j++)
		{
			buffer[j] = reference[j];
		}
		input2 = Sse2.Xor(buffer.As<Vector128<byte>>(), tweak);
		input2 = _dataAesCore.DecryptBlock(input2);
		output = Sse2.Xor(input2, tweak);
	}

	private void EncryptPartialFinalBlock(ref Vector128<byte> input, ref Vector128<byte> output, Vector128<byte> tweak, int finalBlockLength)
	{
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		ref Vector128<byte> reference = ref global::System.Runtime.CompilerServices.Unsafe.Subtract<Vector128<byte>>(ref output, 1);
		Buffer16 buffer = default(Buffer16);
		ref Buffer16 reference2 = ref global::System.Runtime.CompilerServices.Unsafe.As<Vector128<byte>, Buffer16>(ref output);
		Buffer16 buffer2 = global::System.Runtime.CompilerServices.Unsafe.As<Vector128<byte>, Buffer16>(ref input);
		ref Buffer16 reference3 = ref global::System.Runtime.CompilerServices.Unsafe.As<Vector128<byte>, Buffer16>(ref reference);
		for (int i = 0; i < finalBlockLength; i++)
		{
			reference2[i] = reference3[i];
			buffer[i] = buffer2[i];
		}
		for (int j = finalBlockLength; j < 16; j++)
		{
			buffer[j] = reference3[j];
		}
		Vector128<byte> input2 = Sse2.Xor(buffer.As<Vector128<byte>>(), tweak);
		input2 = _dataAesCore.EncryptBlock(input2);
		reference = Sse2.Xor(input2, tweak);
	}

	[MethodImpl(256)]
	private static Vector128<byte> Gf128Mul(Vector128<byte> iv, Vector128<byte> mask)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		Vector128<byte> val = Vector128.AsByte<ulong>(Sse2.Add(Vector128.AsUInt64<byte>(iv), Vector128.AsUInt64<byte>(iv)));
		Vector128<byte> val2 = Vector128.AsByte<int>(Sse2.Shuffle(Vector128.AsInt32<byte>(iv), (byte)19));
		val2 = Vector128.AsByte<int>(Sse2.ShiftRightArithmetic(Vector128.AsInt32<byte>(val2), (byte)31));
		val2 = Sse2.And(mask, val2);
		return Sse2.Xor(val, val2);
	}
}
