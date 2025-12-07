using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public class AesXtsFile : IFile
{
	private UniqueRef<IFile> _baseFile;

	internal const int HeaderLength = 16384;

	[field: CompilerGenerated]
	private U8String Path
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private byte[] KekSeed
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private byte[] VerificationKey
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private int BlockSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private OpenMode Mode
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public AesXtsFileHeader Header
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	public AesXtsFile(OpenMode mode, ref UniqueRef<IFile> baseFile, U8String path, global::System.ReadOnlySpan<byte> kekSeed, global::System.ReadOnlySpan<byte> verificationKey, int blockSize)
	{
		Mode = mode;
		Path = path;
		KekSeed = kekSeed.ToArray();
		VerificationKey = verificationKey.ToArray();
		BlockSize = blockSize;
		Header = new AesXtsFileHeader(baseFile.Get);
		baseFile.Get.GetSize(out var size).ThrowIfFailure();
		if (!Header.TryDecryptHeader(((object)Path).ToString(), KekSeed, VerificationKey))
		{
			ThrowHelper.ThrowResult(ResultFs.AesXtsFileSystemFileHeaderCorruptedOnFileOpen.Value, "NAX0 key derivation failed.");
		}
		if (16384 + Alignment.AlignUp<long>(Header.Size, 16uL) > size)
		{
			ThrowHelper.ThrowResult(ResultFs.AesXtsFileSystemFileSizeCorruptedOnFileOpen.Value, "NAX0 key derivation failed.");
		}
		SubStorage subStorage = new SubStorage(new FileStorage(baseFile.Get), 16384L, size - 16384);
		subStorage.SetResizable(isResizable: true);
		BaseStorage = new CachedStorage(new Aes128XtsStorage(subStorage, global::System.Span<byte>.op_Implicit(Header.DecryptedKey1), global::System.Span<byte>.op_Implicit(Header.DecryptedKey2), BlockSize, leaveOpen: true), 4, leaveOpen: true);
		_baseFile = new UniqueRef<IFile>(ref baseFile);
	}

	public byte[] GetKey()
	{
		byte[] array = new byte[32];
		global::System.Array.Copy((global::System.Array)Header.DecryptedKey1, 0, (global::System.Array)array, 0, 16);
		global::System.Array.Copy((global::System.Array)Header.DecryptedKey2, 0, (global::System.Array)array, 16, 16);
		return array;
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		Result result = DryRead(out var outReadSize, offset, destination.Length, in option, Mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = BaseStorage.Read(offset, destination.Slice(0, (int)outReadSize));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		bytesRead = outReadSize;
		return Result.Success;
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		Result result = DryWrite(out var needsAppend, offset, source.Length, in option, Mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (needsAppend)
		{
			result = DoSetSize(offset + source.Length);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		result = BaseStorage.Write(offset, source);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (option.HasFlushFlag())
		{
			return Flush();
		}
		return Result.Success;
	}

	protected override Result DoFlush()
	{
		return BaseStorage.Flush();
	}

	protected override Result DoGetSize(out long size)
	{
		size = Header.Size;
		return Result.Success;
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoSetSize(long size)
	{
		Header.SetSize(size, VerificationKey);
		Result result = _baseFile.Get.Write(0L, global::System.ReadOnlySpan<byte>.op_Implicit(Header.ToBytes(writeDecryptedKey: false)));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return BaseStorage.SetSize(Alignment.AlignUp<long>(size, 16uL));
	}

	public override void Dispose()
	{
		BaseStorage.Flush();
		BaseStorage.Dispose();
		_baseFile.Destroy();
		base.Dispose();
	}
}
