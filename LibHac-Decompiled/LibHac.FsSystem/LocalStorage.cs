using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Tools.FsSystem;

namespace LibHac.FsSystem;

public class LocalStorage : IStorage
{
	[field: CompilerGenerated]
	private string Path
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private FileStream Stream
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private StreamStorage Storage
	{
		[CompilerGenerated]
		get;
	}

	public LocalStorage(string path, FileAccess access)
		: this(path, access, (FileMode)3)
	{
	}//IL_0002: Unknown result type (might be due to invalid IL or missing references)


	public LocalStorage(string path, FileAccess access, FileMode mode)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected O, but got Unknown
		Path = path;
		Stream = new FileStream(Path, mode, access);
		Storage = new StreamStorage((Stream)(object)Stream, leaveOpen: false);
	}

	public override void Dispose()
	{
		Storage?.Dispose();
		FileStream stream = Stream;
		if (stream != null)
		{
			((Stream)stream).Dispose();
		}
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return Storage.Read(offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return Storage.Write(offset, source);
	}

	public override Result Flush()
	{
		return Storage.Flush();
	}

	public override Result SetSize(long size)
	{
		return ResultFs.NotImplemented.Log();
	}

	public override Result GetSize(out long size)
	{
		return Storage.GetSize(out size);
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
