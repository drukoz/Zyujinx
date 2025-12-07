using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public class Aes128CtrTransform
{
	private const int BlockSize = 128;

	private const int BlockSizeBytes = 16;

	public readonly byte[] Counter = new byte[16];

	private readonly ICryptoTransform _encryptor;

	public Aes128CtrTransform(byte[] key, byte[] counter)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (counter == null)
		{
			throw new ArgumentNullException("counter");
		}
		if (key.Length != 16)
		{
			throw new ArgumentException($"{"key"} must be {16} bytes long");
		}
		if (counter.Length != 16)
		{
			throw new ArgumentException($"{"counter"} must be {16} bytes long");
		}
		Aes val = Aes.Create();
		if (val == null)
		{
			throw new CryptographicException("Unable to create AES object");
		}
		((SymmetricAlgorithm)val).Mode = (CipherMode)2;
		((SymmetricAlgorithm)val).Padding = (PaddingMode)1;
		_encryptor = ((SymmetricAlgorithm)val).CreateEncryptor(key, new byte[16]);
		global::System.Array.Copy((global::System.Array)counter, (global::System.Array)Counter, 16);
	}

	public int TransformBlock(global::System.Span<byte> data)
	{
		int num = BitUtil.DivideUp<int>(data.Length, 16) * 16;
		byte[] array = ArrayPool<byte>.Shared.Rent(num);
		try
		{
			((global::System.Array)Counter).CopyTo((global::System.Array)array, 0);
			FillDecryptedCounter(MemoryExtensions.AsSpan<byte>(array, 0, num));
			_encryptor.TransformBlock(array, 0, num, array, 0);
			Utilities.XorArrays(data, global::System.ReadOnlySpan<byte>.op_Implicit(array));
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(array, false);
		}
		return data.Length;
	}

	public static void FillDecryptedCounter(global::System.Span<byte> buffer)
	{
		global::System.Span<ulong> span = MemoryMarshal.Cast<byte, ulong>(buffer);
		ulong num = span[0];
		ulong num2 = BinaryPrimitives.ReverseEndianness(span[1]);
		for (int i = 2; i < span.Length; i += 2)
		{
			num2++;
			span[i] = num;
			span[i + 1] = BinaryPrimitives.ReverseEndianness(num2);
		}
	}
}
