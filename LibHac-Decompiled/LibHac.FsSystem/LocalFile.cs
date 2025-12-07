using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.FsSystem;

namespace LibHac.FsSystem;

public class LocalFile : IFile
{
	[field: CompilerGenerated]
	private FileStream Stream
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private StreamFile File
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

	public LocalFile(string path, OpenMode mode)
	{
		LocalFileSystem.OpenFileInternal(out var stream, path, mode).ThrowIfFailure();
		Mode = mode;
		Stream = stream;
		File = new StreamFile((Stream)(object)Stream, mode);
	}

	public LocalFile(FileStream stream, OpenMode mode)
	{
		Mode = mode;
		Stream = stream;
		File = new StreamFile((Stream)(object)Stream, mode);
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
		return File.Read(out bytesRead, offset, destination.Slice(0, (int)outReadSize), in option);
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		bool needsAppend;
		Result result = DryWrite(out needsAppend, offset, source.Length, in option, Mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return File.Write(offset, source, in option);
	}

	protected override Result DoFlush()
	{
		try
		{
			return File.Flush();
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return ResultFs.UnexpectedInLocalFileSystemC.Log();
		}
	}

	protected override Result DoGetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		try
		{
			return File.GetSize(out size);
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return ResultFs.UnexpectedInLocalFileSystemD.Log();
		}
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return ResultFs.NotImplemented.Log();
	}

	protected override Result DoSetSize(long size)
	{
		try
		{
			File.SetSize(size);
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
		return Result.Success;
	}

	public override void Dispose()
	{
		File?.Dispose();
		FileStream stream = Stream;
		if (stream != null)
		{
			((Stream)stream).Dispose();
		}
		base.Dispose();
	}
}
