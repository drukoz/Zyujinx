using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem;

public class FileReader
{
	private const int BufferSize = 16;

	private IFile _file;

	private byte[] _buffer;

	private long _start;

	[field: CompilerGenerated]
	public long Position
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public FileReader(IFile file)
	{
		_file = file;
		_buffer = new byte[16];
	}

	public FileReader(IFile file, long start)
	{
		_file = file;
		_start = start;
		_buffer = new byte[16];
	}

	private void FillBuffer(long offset, int count, bool updatePosition)
	{
		_file.Read(out var _, _start + offset, MemoryExtensions.AsSpan<byte>(_buffer, 0, count)).ThrowIfFailure();
		if (updatePosition)
		{
			Position = offset + count;
		}
	}

	public byte ReadUInt8(long offset, bool updatePosition)
	{
		FillBuffer(offset, 1, updatePosition);
		return _buffer[0];
	}

	public sbyte ReadInt8(long offset, bool updatePosition)
	{
		FillBuffer(offset, 1, updatePosition);
		return (sbyte)_buffer[0];
	}

	public ushort ReadUInt16(long offset, bool updatePosition)
	{
		FillBuffer(offset, 2, updatePosition);
		return MemoryMarshal.Read<ushort>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
	}

	public short ReadInt16(long offset, bool updatePosition)
	{
		FillBuffer(offset, 2, updatePosition);
		return MemoryMarshal.Read<short>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
	}

	public int ReadUInt24(long offset, bool updatePosition)
	{
		FillBuffer(offset, 3, updatePosition);
		return MemoryMarshal.Read<int>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer)) & 0xFFFFFF;
	}

	public int ReadInt24(long offset, bool updatePosition)
	{
		FillBuffer(offset, 3, updatePosition);
		return SignExtend32(MemoryMarshal.Read<int>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer)), 24);
	}

	public uint ReadUInt32(long offset, bool updatePosition)
	{
		FillBuffer(offset, 4, updatePosition);
		return MemoryMarshal.Read<uint>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
	}

	public int ReadInt32(long offset, bool updatePosition)
	{
		FillBuffer(offset, 4, updatePosition);
		return MemoryMarshal.Read<int>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
	}

	public ulong ReadUInt64(long offset, bool updatePosition)
	{
		FillBuffer(offset, 8, updatePosition);
		return MemoryMarshal.Read<ulong>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
	}

	public long ReadInt64(long offset, bool updatePosition)
	{
		FillBuffer(offset, 8, updatePosition);
		return MemoryMarshal.Read<long>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
	}

	public float ReadSingle(long offset, bool updatePosition)
	{
		FillBuffer(offset, 4, updatePosition);
		return MemoryMarshal.Read<float>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
	}

	public double ReadDouble(long offset, bool updatePosition)
	{
		FillBuffer(offset, 8, updatePosition);
		return MemoryMarshal.Read<double>(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
	}

	public byte[] ReadBytes(long offset, int length, bool updatePosition)
	{
		byte[] array = new byte[length];
		_file.Read(out var _, offset, global::System.Span<byte>.op_Implicit(array)).ThrowIfFailure();
		if (updatePosition)
		{
			Position = offset + length;
		}
		return array;
	}

	public void ReadBytes(global::System.Span<byte> destination, long offset, bool updatePosition)
	{
		_file.Read(out var _, offset, destination).ThrowIfFailure();
		if (updatePosition)
		{
			Position = offset + destination.Length;
		}
	}

	public string ReadAscii(long offset, int length, bool updatePosition)
	{
		byte[] array = new byte[length];
		_file.Read(out var _, offset, global::System.Span<byte>.op_Implicit(array)).ThrowIfFailure();
		if (updatePosition)
		{
			Position = offset + length;
		}
		return Encoding.ASCII.GetString(array);
	}

	public byte ReadUInt8(long offset)
	{
		return ReadUInt8(offset, updatePosition: true);
	}

	public sbyte ReadInt8(long offset)
	{
		return ReadInt8(offset, updatePosition: true);
	}

	public ushort ReadUInt16(long offset)
	{
		return ReadUInt16(offset, updatePosition: true);
	}

	public short ReadInt16(long offset)
	{
		return ReadInt16(offset, updatePosition: true);
	}

	public int ReadUInt24(long offset)
	{
		return ReadUInt24(offset, updatePosition: true);
	}

	public int ReadInt24(long offset)
	{
		return ReadInt24(offset, updatePosition: true);
	}

	public uint ReadUInt32(long offset)
	{
		return ReadUInt32(offset, updatePosition: true);
	}

	public int ReadInt32(long offset)
	{
		return ReadInt32(offset, updatePosition: true);
	}

	public ulong ReadUInt64(long offset)
	{
		return ReadUInt64(offset, updatePosition: true);
	}

	public long ReadInt64(long offset)
	{
		return ReadInt64(offset, updatePosition: true);
	}

	public float ReadSingle(long offset)
	{
		return ReadSingle(offset, updatePosition: true);
	}

	public double ReadDouble(long offset)
	{
		return ReadDouble(offset, updatePosition: true);
	}

	public byte[] ReadBytes(long offset, int length)
	{
		return ReadBytes(offset, length, updatePosition: true);
	}

	public void ReadBytes(global::System.Span<byte> destination, long offset)
	{
		ReadBytes(destination, offset, updatePosition: true);
	}

	public string ReadAscii(long offset, int length)
	{
		return ReadAscii(offset, length, updatePosition: true);
	}

	public byte ReadUInt8()
	{
		return ReadUInt8(Position, updatePosition: true);
	}

	public sbyte ReadInt8()
	{
		return ReadInt8(Position, updatePosition: true);
	}

	public ushort ReadUInt16()
	{
		return ReadUInt16(Position, updatePosition: true);
	}

	public short ReadInt16()
	{
		return ReadInt16(Position, updatePosition: true);
	}

	public int ReadUInt24()
	{
		return ReadUInt24(Position, updatePosition: true);
	}

	public int ReadInt24()
	{
		return ReadInt24(Position, updatePosition: true);
	}

	public uint ReadUInt32()
	{
		return ReadUInt32(Position, updatePosition: true);
	}

	public int ReadInt32()
	{
		return ReadInt32(Position, updatePosition: true);
	}

	public ulong ReadUInt64()
	{
		return ReadUInt64(Position, updatePosition: true);
	}

	public long ReadInt64()
	{
		return ReadInt64(Position, updatePosition: true);
	}

	public float ReadSingle()
	{
		return ReadSingle(Position, updatePosition: true);
	}

	public double ReadDouble()
	{
		return ReadDouble(Position, updatePosition: true);
	}

	public byte[] ReadBytes(int length)
	{
		return ReadBytes(Position, length, updatePosition: true);
	}

	public void ReadBytes(global::System.Span<byte> destination)
	{
		ReadBytes(destination, Position, updatePosition: true);
	}

	public string ReadAscii(int length)
	{
		return ReadAscii(Position, length, updatePosition: true);
	}

	public static int SignExtend32(int value, int bits)
	{
		int num = 32 - bits;
		return value << num >> num;
	}
}
