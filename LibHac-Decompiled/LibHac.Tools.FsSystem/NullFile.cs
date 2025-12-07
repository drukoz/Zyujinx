using System;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem;

public class NullFile : IFile
{
	[field: CompilerGenerated]
	private OpenMode Mode
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private long Length
	{
		[CompilerGenerated]
		get;
	}

	public NullFile()
	{
		Mode = OpenMode.ReadWrite;
	}

	public NullFile(long length)
		: this()
	{
		Length = length;
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		bytesRead = 0L;
		long outReadSize;
		Result result = DryRead(out outReadSize, offset, destination.Length, in option, Mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		destination.Slice(0, (int)outReadSize).Clear();
		bytesRead = outReadSize;
		return Result.Success;
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		return Result.Success;
	}

	protected override Result DoFlush()
	{
		return Result.Success;
	}

	protected override Result DoGetSize(out long size)
	{
		size = Length;
		return Result.Success;
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return Result.Success;
	}

	protected override Result DoSetSize(long size)
	{
		return ResultFs.UnsupportedOperation.Log();
	}
}
