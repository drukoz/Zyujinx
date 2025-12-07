using System;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.IStorage" /> that returns all zeros when read, and does nothing on write.
/// </summary>
public class NullStorage : IStorage
{
	[field: CompilerGenerated]
	private long Length
	{
		[CompilerGenerated]
		get;
	}

	public NullStorage()
	{
	}

	public NullStorage(long length)
	{
		Length = length;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		destination.Clear();
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return Result.Success;
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.NotImplemented.Log();
	}

	public override Result GetSize(out long size)
	{
		size = Length;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return Result.Success;
	}
}
