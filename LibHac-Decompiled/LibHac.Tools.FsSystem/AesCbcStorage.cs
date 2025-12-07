using System;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class AesCbcStorage : SectorStorage
{
	private const int BlockSize = 16;

	private readonly byte[] _key;

	private readonly byte[] _iv;

	private readonly long _size;

	public AesCbcStorage(IStorage baseStorage, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool leaveOpen)
		: base(baseStorage, 16, leaveOpen)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		if (key.Length != 16)
		{
			throw new ArgumentException("key", $"Key must be {16} bytes long");
		}
		if (iv.Length != 16)
		{
			throw new ArgumentException("iv", $"Counter must be {16} bytes long");
		}
		_key = key.ToArray();
		_iv = iv.ToArray();
		baseStorage.GetSize(out _size).ThrowIfFailure();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		Result result = IStorage.CheckAccessRange(offset, destination.Length, _size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = base.Read(offset, destination);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetDecryptor(out var decryptor, offset);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		decryptor.Transform(global::System.Span<byte>.op_Implicit(destination), destination);
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	private Result GetDecryptor(out ICipher decryptor, long offset)
	{
		if (offset == 0L)
		{
			decryptor = Aes.CreateCbcDecryptor(global::System.ReadOnlySpan<byte>.op_Implicit(_key), global::System.ReadOnlySpan<byte>.op_Implicit(_iv));
			return Result.Success;
		}
		UnsafeHelpers.SkipParamInit<ICipher>(out decryptor);
		global::System.Span<byte> span = stackalloc byte[16];
		Result result = base.BaseStorage.Read(offset - 16, span);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		ICipher cipher = Aes.CreateCbcDecryptor(global::System.ReadOnlySpan<byte>.op_Implicit(_key), global::System.ReadOnlySpan<byte>.op_Implicit(_iv));
		cipher.Transform(global::System.Span<byte>.op_Implicit(span), span);
		decryptor = cipher;
		return Result.Success;
	}
}
