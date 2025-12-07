using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class StorageStream : Stream
{
	private long _length;

	[field: CompilerGenerated]
	private IStorage BaseStorage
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

	[field: CompilerGenerated]
	public override bool CanRead
	{
		[CompilerGenerated]
		get;
	}

	public override bool CanSeek => true;

	[field: CompilerGenerated]
	public override bool CanWrite
	{
		[CompilerGenerated]
		get;
	}

	public override long Length => _length;

	[field: CompilerGenerated]
	public override long Position
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public StorageStream(IStorage baseStorage, FileAccess access, bool leaveOpen)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		BaseStorage = baseStorage;
		LeaveOpen = leaveOpen;
		baseStorage.GetSize(out _length).ThrowIfFailure();
		CanRead = ((global::System.Enum)access).HasFlag((global::System.Enum)(object)(FileAccess)1);
		CanWrite = ((global::System.Enum)access).HasFlag((global::System.Enum)(object)(FileAccess)2);
	}

	public override int Read(byte[] buffer, int offset, int count)
	{
		int num = (int)Math.Min((long)count, ((Stream)this).Length - ((Stream)this).Position);
		BaseStorage.Read(((Stream)this).Position, MemoryExtensions.AsSpan<byte>(buffer, offset, num)).ThrowIfFailure();
		((Stream)this).Position = ((Stream)this).Position + num;
		return num;
	}

	public override void Write(byte[] buffer, int offset, int count)
	{
		BaseStorage.Write(((Stream)this).Position, global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(buffer, offset, count))).ThrowIfFailure();
		((Stream)this).Position = ((Stream)this).Position + count;
	}

	public override void Flush()
	{
		BaseStorage.Flush();
	}

	public override long Seek(long offset, SeekOrigin origin)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected I4, but got Unknown
		switch ((int)origin)
		{
		case 0:
			((Stream)this).Position = offset;
			break;
		case 1:
			((Stream)this).Position = ((Stream)this).Position + offset;
			break;
		case 2:
			((Stream)this).Position = ((Stream)this).Length - offset;
			break;
		}
		return ((Stream)this).Position;
	}

	public override void SetLength(long value)
	{
		BaseStorage.SetSize(value).ThrowIfFailure();
		BaseStorage.GetSize(out _length).ThrowIfFailure();
	}

	protected override void Dispose(bool disposing)
	{
		if (!LeaveOpen)
		{
			BaseStorage?.Dispose();
		}
		((Stream)this).Dispose(disposing);
	}
}
