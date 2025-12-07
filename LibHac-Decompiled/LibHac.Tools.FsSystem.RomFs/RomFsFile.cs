using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem.RomFs;

public class RomFsFile : IFile
{
	[field: CompilerGenerated]
	private IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private long Offset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private long Size
	{
		[CompilerGenerated]
		get;
	}

	public RomFsFile(IStorage baseStorage, long offset, long size)
	{
		BaseStorage = baseStorage;
		Offset = offset;
		Size = size;
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		Result result = DryRead(out var outReadSize, offset, destination.Length, in option, OpenMode.Read);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long offset2 = Offset + offset;
		result = ConvertToApplicationResult(BaseStorage.Read(offset2, destination.Slice(0, (int)outReadSize)));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		bytesRead = outReadSize;
		return Result.Success;
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		return ResultFs.UnsupportedWriteForRomFsFile.Log();
	}

	protected override Result DoFlush()
	{
		return Result.Success;
	}

	protected override Result DoGetSize(out long size)
	{
		size = Size;
		return Result.Success;
	}

	protected override Result DoSetSize(long size)
	{
		return ResultFs.UnsupportedWriteForRomFsFile.Log();
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return ResultFs.NotImplemented.Log();
	}

	public Result ConvertToApplicationResult(Result result)
	{
		return RomFsFileSystem.ConvertRomFsDriverPrivateResult(result);
	}
}
