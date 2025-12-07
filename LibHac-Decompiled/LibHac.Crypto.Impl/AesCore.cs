using System;
using System.Security.Cryptography;
using LibHac.Common;

namespace LibHac.Crypto.Impl;

public struct AesCore
{
	private ICryptoTransform _transform;

	private bool _isDecrypting;

	public void Initialize(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, CipherMode mode, bool isDecrypting)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		Aes val = Aes.Create();
		if (val == null)
		{
			throw new CryptographicException("Unable to create AES object");
		}
		((SymmetricAlgorithm)val).Key = key.ToArray();
		((SymmetricAlgorithm)val).Mode = mode;
		((SymmetricAlgorithm)val).Padding = (PaddingMode)1;
		if (!iv.IsEmpty)
		{
			((SymmetricAlgorithm)val).IV = iv.ToArray();
		}
		_transform = (isDecrypting ? ((SymmetricAlgorithm)val).CreateDecryptor() : ((SymmetricAlgorithm)val).CreateEncryptor());
		_isDecrypting = isDecrypting;
	}

	public int Encrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return Transform(input, output);
	}

	public int Decrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return Transform(input, output);
	}

	public int Encrypt(byte[] input, byte[] output, int length)
	{
		return Transform(input, output, length);
	}

	public int Decrypt(byte[] input, byte[] output, int length)
	{
		return Transform(input, output, length);
	}

	private int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		RentedArray<byte> rentedArray = new RentedArray<byte>(input.Length);
		try
		{
			input.CopyTo(global::System.Span<byte>.op_Implicit(rentedArray.Array));
			int num = Transform(rentedArray.Array, rentedArray.Array, input.Length);
			rentedArray.Span.Slice(0, num).CopyTo(output);
			return num;
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	private int Transform(byte[] input, byte[] output, int length)
	{
		return _transform.TransformBlock(input, 0, length, output, 0);
	}
}
