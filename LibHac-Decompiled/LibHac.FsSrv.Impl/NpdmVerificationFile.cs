using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IFile" />. When reading, calculates a hash of the entire file and compares it to the file's
/// original hash to ensure the file hasn't been modified.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class NpdmVerificationFile : IFile
{
	private readonly NpdmHash _hash;

	private UniqueRef<IFile> _baseFile;

	public NpdmVerificationFile(ref UniqueRef<IFile> baseFile, NpdmHash hash)
	{
		_hash = hash;
		_baseFile = UniqueRef<IFile>.Create(ref baseFile);
	}

	public override void Dispose()
	{
		_baseFile.Destroy();
		base.Dispose();
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		Result result = DryRead(out var outReadSize, offset, destination.Length, in option, OpenMode.Read);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		byte[] npdmData = null;
		byte[] hashData = default(byte[]);
		result = ReadAndCalculateNpdmHash();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(hashData)), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<NpdmHash, byte>(in _hash, 32), global::System.Runtime.CompilerServices.Unsafe.SizeOf<NpdmHash>()))
		{
			return ResultFs.InvalidNspdVerificationData.Log();
		}
		MemoryExtensions.AsSpan<byte>(npdmData, (int)offset, (int)outReadSize).CopyTo(destination);
		return Result.Success;
		[CompilerGenerated]
		Result ReadAndCalculateNpdmHash()
		{
			hashData = new byte[32];
			Result size2 = _baseFile.Get.GetSize(out var size);
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
			npdmData = new byte[size];
			IFile get = _baseFile.Get;
			long offset2 = 0L;
			global::System.Span<byte> destination2 = global::System.Span<byte>.op_Implicit(npdmData);
			ReadOption option2 = ReadOption.None;
			size2 = get.Read(out var bytesRead2, offset2, destination2, in option2);
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
			Sha256.GenerateSha256Hash(global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(npdmData, 0, (int)bytesRead2)), global::System.Span<byte>.op_Implicit(hashData));
			return Result.Success;
		}
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		return _baseFile.Get.Write(offset, source, in option).Ret();
	}

	protected override Result DoFlush()
	{
		return _baseFile.Get.Flush().Ret();
	}

	protected override Result DoSetSize(long size)
	{
		return _baseFile.Get.SetSize(size).Ret();
	}

	protected override Result DoGetSize(out long size)
	{
		return _baseFile.Get.GetSize(out size).Ret();
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return _baseFile.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer).Ret();
	}
}
