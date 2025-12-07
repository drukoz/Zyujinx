using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem;

public class NxFileStream : Stream
{
	private long _length;

	[field: CompilerGenerated]
	private IFile BaseFile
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
	private OpenMode Mode
	{
		[CompilerGenerated]
		get;
	}

	public override bool CanRead => ((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenMode.Read);

	public override bool CanSeek => true;

	public override bool CanWrite => ((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenMode.Write);

	public override long Length => _length;

	[field: CompilerGenerated]
	public override long Position
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public NxFileStream(IFile baseFile, bool leaveOpen)
		: this(baseFile, OpenMode.ReadWrite, leaveOpen)
	{
	}

	public NxFileStream(IFile baseFile, OpenMode mode, bool leaveOpen)
	{
		BaseFile = baseFile;
		Mode = mode;
		LeaveOpen = leaveOpen;
		baseFile.GetSize(out _length).ThrowIfFailure();
	}

	public override int Read(byte[] buffer, int offset, int count)
	{
		BaseFile.Read(out var bytesRead, ((Stream)this).Position, MemoryExtensions.AsSpan<byte>(buffer, offset, count)).ThrowIfFailure();
		((Stream)this).Position = ((Stream)this).Position + bytesRead;
		return (int)bytesRead;
	}

	public override void Write(byte[] buffer, int offset, int count)
	{
		BaseFile.Write(((Stream)this).Position, global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(buffer, offset, count))).ThrowIfFailure();
		((Stream)this).Position = ((Stream)this).Position + count;
	}

	public override void Flush()
	{
		BaseFile.Flush().ThrowIfFailure();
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
		BaseFile.SetSize(value).ThrowIfFailure();
		BaseFile.GetSize(out _length).ThrowIfFailure();
	}

	protected override void Dispose(bool disposing)
	{
		if (!LeaveOpen)
		{
			BaseFile?.Dispose();
		}
		((Stream)this).Dispose(disposing);
	}
}
