using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using LibHac.Common;

namespace LibHac.Crypto.Impl;

public struct AesXtsMode
{
	private AesCore _dataAesCore;

	private AesCore _tweakAesCore;

	public Buffer16 Iv;

	public void Initialize(global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, bool isDecrypting)
	{
		_dataAesCore = default(AesCore);
		_tweakAesCore = default(AesCore);
		_dataAesCore.Initialize(key1, global::System.ReadOnlySpan<byte>.Empty, (CipherMode)2, isDecrypting);
		_tweakAesCore.Initialize(key2, global::System.ReadOnlySpan<byte>.Empty, (CipherMode)2, isDecrypting: false);
		Iv = global::System.Runtime.CompilerServices.Unsafe.ReadUnaligned<Buffer16>(ref MemoryMarshal.GetReference<byte>(iv));
	}

	public int Encrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Min(input.Length, output.Length);
		int num2 = num >> 4;
		int num3 = num & 0xF;
		if (num < 16)
		{
			throw new ArgumentException();
		}
		Buffer16 value = default(Buffer16);
		_tweakAesCore.Encrypt(Iv, value);
		RentedArray<byte> rentedArray = new RentedArray<byte>(num2 * 16);
		try
		{
			value = FillTweakBuffer(value, MemoryMarshal.Cast<byte, Buffer16>(rentedArray.Span));
			Utilities.XorArrays(output, input, global::System.Span<byte>.op_Implicit(rentedArray.Span));
			_dataAesCore.Encrypt(global::System.Span<byte>.op_Implicit(output.Slice(0, num2 * 16)), output);
			Utilities.XorArrays(output, global::System.Span<byte>.op_Implicit(output), global::System.ReadOnlySpan<byte>.op_Implicit(rentedArray.Array));
			if (num3 != 0)
			{
				Buffer16 buffer = global::System.Runtime.CompilerServices.Unsafe.Add<Buffer16>(ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Buffer16>(ref MemoryMarshal.GetReference<byte>(input)), num2);
				ref Buffer16 reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Buffer16>(ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Buffer16>(ref MemoryMarshal.GetReference<byte>(output)), num2);
				ref Buffer16 reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Subtract<Buffer16>(ref reference, 1);
				Buffer16 input2 = default(Buffer16);
				for (int i = 0; i < num3; i++)
				{
					reference[i] = reference2[i];
					input2[i] = buffer[i];
				}
				for (int j = num3; j < 16; j++)
				{
					input2[j] = reference2[j];
				}
				XorBuffer(ref input2, ref input2, ref value);
				_dataAesCore.Encrypt(input2, input2);
				XorBuffer(ref reference2, ref input2, ref value);
			}
			return num;
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	public int Decrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Min(input.Length, output.Length);
		int num2 = num >> 4;
		int num3 = num & 0xF;
		if (num < 16)
		{
			throw new ArgumentException();
		}
		if (num3 != 0)
		{
			num2--;
		}
		Buffer16 value = default(Buffer16);
		_tweakAesCore.Encrypt(Iv, value);
		if (num2 > 0)
		{
			RentedArray<byte> rentedArray = new RentedArray<byte>(num2 * 16);
			try
			{
				value = FillTweakBuffer(value, MemoryMarshal.Cast<byte, Buffer16>(rentedArray.Span));
				Utilities.XorArrays(output, input, global::System.Span<byte>.op_Implicit(rentedArray.Span));
				_dataAesCore.Decrypt(global::System.Span<byte>.op_Implicit(output.Slice(0, num2 * 16)), output);
				Utilities.XorArrays(output, global::System.Span<byte>.op_Implicit(output), global::System.Span<byte>.op_Implicit(rentedArray.Span));
			}
			finally
			{
				rentedArray.Dispose();
			}
		}
		if (num3 != 0)
		{
			Buffer16 buffer = value;
			Gf128Mul(ref buffer);
			Buffer16 input2 = global::System.Runtime.CompilerServices.Unsafe.Add<Buffer16>(ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Buffer16>(ref MemoryMarshal.GetReference<byte>(input)), num2);
			ref Buffer16 reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Buffer16>(ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Buffer16>(ref MemoryMarshal.GetReference<byte>(output)), num2);
			Buffer16 output2 = default(Buffer16);
			XorBuffer(ref output2, ref input2, ref buffer);
			_dataAesCore.Decrypt(output2, output2);
			XorBuffer(ref reference, ref output2, ref buffer);
			ref Buffer16 reference2 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Buffer16>(ref reference, 1);
			Buffer16 buffer2 = global::System.Runtime.CompilerServices.Unsafe.Add<Buffer16>(ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Buffer16>(ref MemoryMarshal.GetReference<byte>(input)), num2 + 1);
			for (int i = 0; i < num3; i++)
			{
				reference2[i] = reference[i];
				output2[i] = buffer2[i];
			}
			for (int j = num3; j < 16; j++)
			{
				output2[j] = reference[j];
			}
			XorBuffer(ref output2, ref output2, ref value);
			_dataAesCore.Decrypt(output2, output2);
			XorBuffer(ref reference, ref output2, ref value);
		}
		return num;
	}

	private static Buffer16 FillTweakBuffer(Buffer16 initialTweak, global::System.Span<Buffer16> tweakBuffer)
	{
		for (int i = 0; i < tweakBuffer.Length; i++)
		{
			tweakBuffer[i] = initialTweak;
			Gf128Mul(ref initialTweak);
		}
		return initialTweak;
	}

	[MethodImpl(256)]
	private static void Gf128Mul(ref Buffer16 buffer)
	{
		global::System.Span<ulong> span = buffer.AsSpan<ulong>();
		ulong num = (ulong)(((long)span[1] >> 63) & 0x87);
		span[1] = (span[1] << 1) | (span[0] >> 63);
		span[0] = (span[0] << 1) ^ num;
	}

	[MethodImpl(256)]
	private static void XorBuffer(ref Buffer16 output, ref Buffer16 input1, ref Buffer16 input2)
	{
		global::System.Span<ulong> span = output.AsSpan<ulong>();
		global::System.Span<ulong> span2 = input1.AsSpan<ulong>();
		global::System.Span<ulong> span3 = input2.AsSpan<ulong>();
		span[0] = span2[0] ^ span3[0];
		span[1] = span2[1] ^ span3[1];
	}
}
