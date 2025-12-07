using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem;

public class AesXtsFileHeader
{
	internal const uint AesXtsFileMagic = 811090254u;

	[field: CompilerGenerated]
	public byte[] Signature
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	} = new byte[32];


	[field: CompilerGenerated]
	public uint Magic
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte[] EncryptedKey1
	{
		[CompilerGenerated]
		get;
	} = new byte[16];


	[field: CompilerGenerated]
	public byte[] EncryptedKey2
	{
		[CompilerGenerated]
		get;
	} = new byte[16];


	[field: CompilerGenerated]
	public long Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public byte[] DecryptedKey1
	{
		[CompilerGenerated]
		get;
	} = new byte[16];


	[field: CompilerGenerated]
	public byte[] DecryptedKey2
	{
		[CompilerGenerated]
		get;
	} = new byte[16];


	[field: CompilerGenerated]
	public byte[] Kek1
	{
		[CompilerGenerated]
		get;
	} = new byte[16];


	[field: CompilerGenerated]
	public byte[] Kek2
	{
		[CompilerGenerated]
		get;
	} = new byte[16];


	public AesXtsFileHeader(IFile aesXtsFile)
	{
		aesXtsFile.GetSize(out var size).ThrowIfFailure();
		if (size < 128)
		{
			ThrowHelper.ThrowResult(ResultFs.AesXtsFileSystemFileHeaderSizeCorruptedOnFileOpen.Value);
		}
		FileReader fileReader = new FileReader(aesXtsFile);
		fileReader.ReadBytes(global::System.Span<byte>.op_Implicit(Signature));
		Magic = fileReader.ReadUInt32();
		fileReader.Position += 4L;
		fileReader.ReadBytes(global::System.Span<byte>.op_Implicit(EncryptedKey1));
		fileReader.ReadBytes(global::System.Span<byte>.op_Implicit(EncryptedKey2));
		Size = fileReader.ReadInt64();
		if (Magic != 811090254)
		{
			ThrowHelper.ThrowResult(ResultFs.AesXtsFileSystemFileNoHeaderOnFileOpen.Value, "Invalid NAX0 magic value");
		}
	}

	public AesXtsFileHeader(byte[] key, long fileSize, string path, byte[] kekSeed, byte[] verificationKey)
	{
		global::System.Array.Copy((global::System.Array)key, 0, (global::System.Array)DecryptedKey1, 0, 16);
		global::System.Array.Copy((global::System.Array)key, 16, (global::System.Array)DecryptedKey2, 0, 16);
		Magic = 811090254u;
		Size = fileSize;
		EncryptHeader(path, kekSeed, verificationKey);
	}

	public void EncryptHeader(string path, byte[] kekSeed, byte[] verificationKey)
	{
		GenerateKek(kekSeed, path);
		EncryptKeys();
		Signature = CalculateHmac(verificationKey);
	}

	public bool TryDecryptHeader(string path, byte[] kekSeed, byte[] verificationKey)
	{
		GenerateKek(kekSeed, path);
		DecryptKeys();
		return Utilities.ArraysEqual(CalculateHmac(verificationKey), Signature);
	}

	public void SetSize(long size, byte[] verificationKey)
	{
		Size = size;
		Signature = CalculateHmac(verificationKey);
	}

	private void DecryptKeys()
	{
		Aes.DecryptEcb128(global::System.ReadOnlySpan<byte>.op_Implicit(EncryptedKey1), global::System.Span<byte>.op_Implicit(DecryptedKey1), global::System.ReadOnlySpan<byte>.op_Implicit(Kek1));
		Aes.DecryptEcb128(global::System.ReadOnlySpan<byte>.op_Implicit(EncryptedKey2), global::System.Span<byte>.op_Implicit(DecryptedKey2), global::System.ReadOnlySpan<byte>.op_Implicit(Kek2));
	}

	private void EncryptKeys()
	{
		Aes.EncryptEcb128(global::System.ReadOnlySpan<byte>.op_Implicit(DecryptedKey1), global::System.Span<byte>.op_Implicit(EncryptedKey1), global::System.ReadOnlySpan<byte>.op_Implicit(Kek1));
		Aes.EncryptEcb128(global::System.ReadOnlySpan<byte>.op_Implicit(DecryptedKey2), global::System.Span<byte>.op_Implicit(EncryptedKey2), global::System.ReadOnlySpan<byte>.op_Implicit(Kek2));
	}

	private void GenerateKek(byte[] kekSeed, string path)
	{
		byte[] array = HMACSHA256.HashData(kekSeed, Encoding.UTF8.GetBytes(path));
		global::System.Array.Copy((global::System.Array)array, 0, (global::System.Array)Kek1, 0, 16);
		global::System.Array.Copy((global::System.Array)array, 16, (global::System.Array)Kek2, 0, 16);
	}

	private byte[] CalculateHmac(byte[] key)
	{
		return HMACSHA256.HashData(MemoryExtensions.AsSpan<byte>(ToBytes(writeDecryptedKey: true), 32).ToArray(), key);
	}

	public byte[] ToBytes(bool writeDecryptedKey)
	{
		uint magic = Magic;
		long size = Size;
		byte[] obj = (writeDecryptedKey ? DecryptedKey1 : EncryptedKey1);
		byte[] array = (writeDecryptedKey ? DecryptedKey2 : EncryptedKey2);
		byte[] array2 = new byte[128];
		global::System.Array.Copy((global::System.Array)Signature, (global::System.Array)array2, 32);
		MemoryMarshal.Write<uint>(MemoryExtensions.AsSpan<byte>(array2, 32), ref magic);
		global::System.Array.Copy((global::System.Array)obj, 0, (global::System.Array)array2, 40, 16);
		global::System.Array.Copy((global::System.Array)array, 0, (global::System.Array)array2, 56, 16);
		MemoryMarshal.Write<long>(MemoryExtensions.AsSpan<byte>(array2, 72), ref size);
		return array2;
	}
}
