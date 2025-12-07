using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Crypto.Impl;

public struct AesCtrMode
{
	private AesCore _aesCore;

	public Buffer16 Iv;

	public void Initialize(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv)
	{
		_aesCore = default(AesCore);
		_aesCore.Initialize(key, global::System.ReadOnlySpan<byte>.Empty, (CipherMode)2, isDecrypting: false);
		Iv = global::System.Runtime.CompilerServices.Unsafe.ReadUnaligned<Buffer16>(ref MemoryMarshal.GetReference<byte>(iv));
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		int num = BitUtil.DivideUp<int>(input.Length, 16) * 16;
		RentedArray<byte> rentedArray = new RentedArray<byte>(num);
		try
		{
			FillDecryptedCounter(Iv, rentedArray.Span);
			_aesCore.Encrypt(rentedArray.Array, rentedArray.Array, num);
			Utilities.XorArrays(output, input, global::System.Span<byte>.op_Implicit(rentedArray.Span));
			return Math.Min(input.Length, output.Length);
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	private static void FillDecryptedCounter(global::System.Span<byte> counter, global::System.Span<byte> buffer)
	{
		global::System.Span<ulong> span = MemoryMarshal.Cast<byte, ulong>(buffer);
		global::System.Span<ulong> span2 = MemoryMarshal.Cast<byte, ulong>(counter);
		ulong num = span2[0];
		ulong num2 = BinaryPrimitives.ReverseEndianness(span2[1]);
		for (int i = 0; i < span.Length; i += 2)
		{
			span[i] = num;
			span[i + 1] = BinaryPrimitives.ReverseEndianness(num2);
			num2++;
		}
		span2[1] = BinaryPrimitives.ReverseEndianness(num2);
	}
}
