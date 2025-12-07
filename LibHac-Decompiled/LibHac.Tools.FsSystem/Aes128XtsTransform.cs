using System;
using System.Buffers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public class Aes128XtsTransform
{
	private const int BlockSize = 128;

	private const int BlockSizeBytes = 16;

	private readonly byte[] _cc = new byte[16];

	private readonly bool _decrypting;

	private readonly ICryptoTransform _key1;

	private readonly ICryptoTransform _key2;

	private readonly byte[] _pp = new byte[16];

	private readonly byte[] _t = new byte[16];

	public Aes128XtsTransform(byte[] key1, byte[] key2, bool decrypting)
	{
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		if (key1 == null || key1.Length != 16 || key2 == null || key2.Length != 16)
		{
			throw new ArgumentException($"Each key must be {16} bytes long");
		}
		Aes val = Aes.Create();
		if (val == null)
		{
			throw new CryptographicException("Unable to create AES object");
		}
		((SymmetricAlgorithm)val).Mode = (CipherMode)2;
		((SymmetricAlgorithm)val).Padding = (PaddingMode)1;
		_decrypting = decrypting;
		if (decrypting)
		{
			_key1 = ((SymmetricAlgorithm)val).CreateDecryptor(key1, new byte[16]);
			_key2 = ((SymmetricAlgorithm)val).CreateEncryptor(key2, new byte[16]);
		}
		else
		{
			_key1 = ((SymmetricAlgorithm)val).CreateEncryptor(key1, new byte[16]);
			_key2 = ((SymmetricAlgorithm)val).CreateEncryptor(key2, new byte[16]);
		}
	}

	/// <summary>
	/// Transforms a single block.
	/// </summary>
	/// <param name="buffer"> The input for which to compute the transform.</param>
	/// <param name="offset">The offset into the byte array from which to begin using data.</param>
	/// <param name="count">The number of bytes in the byte array to use as data.</param>
	/// <param name="sector">The sector number of the block</param>
	/// <returns>The number of bytes written.</returns>
	public int TransformBlock(byte[] buffer, int offset, int count, ulong sector)
	{
		int num = count >> 4;
		int num2 = count & 0xF;
		int num3 = Alignment.AlignUp<int>(count, 16uL);
		int num4 = ((num2 != 0) ? (num - 1) : num);
		byte[] array = ArrayPool<byte>.Shared.Rent(num3);
		try
		{
			FillArrayFromSector(array, sector);
			_key2.TransformBlock(array, 0, 16, array, 0);
			FillTweakBuffer(MemoryExtensions.AsSpan<byte>(array, 0, num3));
			if (num4 > 0)
			{
				Utilities.XorArrays(MemoryExtensions.AsSpan<byte>(buffer, offset, num4 * 16), global::System.ReadOnlySpan<byte>.op_Implicit(array));
				_key1.TransformBlock(buffer, offset, num4 * 16, buffer, offset);
				Utilities.XorArrays(MemoryExtensions.AsSpan<byte>(buffer, offset, num4 * 16), global::System.ReadOnlySpan<byte>.op_Implicit(array));
			}
			if (num2 > 0)
			{
				Buffer.BlockCopy((global::System.Array)array, num4 * 16, (global::System.Array)_t, 0, 16);
				if (_decrypting)
				{
					Buffer.BlockCopy((global::System.Array)array, num4 * 16 + 16, (global::System.Array)_cc, 0, 16);
					TweakCrypt(buffer, offset, _pp, 0, _cc);
					int i;
					for (i = 0; i < num2; i++)
					{
						_cc[i] = buffer[16 + i + offset];
						buffer[16 + i + offset] = _pp[i];
					}
					for (; i < 16; i++)
					{
						_cc[i] = _pp[i];
					}
					TweakCrypt(_cc, 0, buffer, offset, _t);
				}
				else
				{
					TweakCrypt(buffer, offset, _cc, 0, _t);
					int j;
					for (j = 0; j < num2; j++)
					{
						_pp[j] = buffer[16 + j + offset];
						buffer[16 + j + offset] = _cc[j];
					}
					for (; j < 16; j++)
					{
						_pp[j] = _cc[j];
					}
					TweakCrypt(_pp, 0, buffer, offset, _t);
				}
			}
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(array, false);
		}
		return count;
	}

	private static void FillTweakBuffer(global::System.Span<byte> buffer)
	{
		global::System.Span<ulong> span = MemoryMarshal.Cast<byte, ulong>(buffer);
		ulong num = span[1];
		ulong num2 = span[0];
		for (int i = 2; i < span.Length; i += 2)
		{
			ulong num3 = (ulong)(((long)num >> 63) & 0x87);
			num = (num << 1) | (num2 >> 63);
			num2 = (num2 << 1) ^ num3;
			span[i + 1] = num;
			span[i] = num2;
		}
	}

	/// <summary>
	/// Fills a byte array from a sector number (little endian)
	/// </summary>
	/// <param name="value">The destination</param>
	/// <param name="sector">The sector number</param>
	private static void FillArrayFromSector(byte[] value, ulong sector)
	{
		for (int num = 15; num >= 0; num--)
		{
			value[num] = (byte)sector;
			sector >>= 8;
		}
	}

	/// <summary>
	/// Performs the Xts TweakCrypt operation
	/// </summary>
	private void TweakCrypt(byte[] inputBuffer, int inputOffset, byte[] outputBuffer, int outputOffset, byte[] t)
	{
		for (int i = 0; i < 16; i++)
		{
			outputBuffer[i + outputOffset] = (byte)(inputBuffer[i + inputOffset] ^ t[i]);
		}
		_key1.TransformBlock(outputBuffer, outputOffset, 16, outputBuffer, outputOffset);
		for (int j = 0; j < 16; j++)
		{
			outputBuffer[j + outputOffset] = (byte)(outputBuffer[j + outputOffset] ^ t[j]);
		}
		MultiplyByX(t);
	}

	/// <summary>
	/// Multiply by x
	/// </summary>
	/// <param name="i">The value to multiply by x (LFSR shift)</param>
	private static void MultiplyByX(byte[] i)
	{
		byte b = 0;
		byte b2 = 0;
		for (int j = 0; j < 16; j++)
		{
			b2 = (byte)(i[j] >> 7);
			i[j] = (byte)((uint)((i[j] << 1) | b) & 0xFFu);
			b = b2;
		}
		if (b2 > 0)
		{
			i[0] ^= 135;
		}
	}
}
