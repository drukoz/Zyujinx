using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class StreamStorage : IStorage
{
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


	[field: CompilerGenerated]
	private long Length
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private bool LeaveOpen
	{
		[CompilerGenerated]
		get;
	}

	public StreamStorage(Stream baseStream, bool leaveOpen)
	{
		BaseStream = baseStream;
		Length = BaseStream.Length;
		LeaveOpen = leaveOpen;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		lock (Locker)
		{
			if (BaseStream.Position != offset)
			{
				BaseStream.Position = offset;
			}
			if (BaseStream.Read(destination) != destination.Length)
			{
				return ResultFs.OutOfRange.Log();
			}
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		lock (Locker)
		{
			if (BaseStream.Position != offset)
			{
				BaseStream.Position = offset;
			}
			BaseStream.Write(source);
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		lock (Locker)
		{
			BaseStream.Flush();
			return Result.Success;
		}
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
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		if (!LeaveOpen)
		{
			Stream baseStream = BaseStream;
			if (baseStream != null)
			{
				baseStream.Dispose();
			}
		}
		base.Dispose();
	}
}
