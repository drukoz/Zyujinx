using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem;

/// <summary>
/// Provides an <see cref="T:LibHac.Fs.Fsa.IFile" /> interface for interacting with a <see cref="T:System.IO.Stream" />
/// </summary>
public class StreamFile : IFile
{
	[field: CompilerGenerated]
	private OpenMode Mode
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private Stream BaseStream
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private object Locker
	{
		[CompilerGenerated]
		get;
	} = new object();


	public StreamFile(Stream baseStream, OpenMode mode)
	{
		BaseStream = baseStream;
		Mode = mode;
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		long outReadSize;
		Result result = DryRead(out outReadSize, offset, destination.Length, in option, Mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		lock (Locker)
		{
			if (BaseStream.Position != offset)
			{
				BaseStream.Position = offset;
			}
			bytesRead = BaseStream.Read(destination.Slice(0, (int)outReadSize));
			return Result.Success;
		}
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		bool needsAppend;
		Result result = DryWrite(out needsAppend, offset, source.Length, in option, Mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		lock (Locker)
		{
			BaseStream.Position = offset;
			BaseStream.Write(source);
		}
		if (option.HasFlushFlag())
		{
			return Flush();
		}
		return Result.Success;
	}

	protected override Result DoFlush()
	{
		lock (Locker)
		{
			BaseStream.Flush();
			return Result.Success;
		}
	}

	protected override Result DoGetSize(out long size)
	{
		lock (Locker)
		{
			size = BaseStream.Length;
			return Result.Success;
		}
	}

	protected override Result DoSetSize(long size)
	{
		lock (Locker)
		{
			BaseStream.SetLength(size);
			return Result.Success;
		}
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return ResultFs.NotImplemented.Log();
	}
}
