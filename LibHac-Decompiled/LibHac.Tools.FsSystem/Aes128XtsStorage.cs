using System;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class Aes128XtsStorage : SectorStorage
{
	private const int BlockSize = 16;

	private readonly byte[] _tempBuffer;

	private Aes128XtsTransform _readTransform;

	private Aes128XtsTransform _writeTransform;

	private readonly byte[] _key1;

	private readonly byte[] _key2;

	private readonly bool _decryptRead;

	public Aes128XtsStorage(IStorage baseStorage, global::System.Span<byte> key, int sectorSize, bool leaveOpen, bool decryptRead = true)
		: base(baseStorage, sectorSize, leaveOpen)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		if (key == global::System.Span<byte>.op_Implicit((byte[])null))
		{
			throw new NullReferenceException("key");
		}
		if (key.Length != 32)
		{
			throw new ArgumentException("key", $"Key must be {32} bytes long");
		}
		_tempBuffer = new byte[sectorSize];
		_decryptRead = decryptRead;
		_key1 = key.Slice(0, 16).ToArray();
		_key2 = key.Slice(16, 16).ToArray();
	}

	public Aes128XtsStorage(IStorage baseStorage, global::System.Span<byte> key1, global::System.Span<byte> key2, int sectorSize, bool leaveOpen, bool decryptRead = true)
		: base(baseStorage, sectorSize, leaveOpen)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		if (key1 == global::System.Span<byte>.op_Implicit((byte[])null))
		{
			throw new NullReferenceException("key1");
		}
		if (key2 == global::System.Span<byte>.op_Implicit((byte[])null))
		{
			throw new NullReferenceException("key2");
		}
		if (key1.Length != 16 || key1.Length != 16)
		{
			throw new ArgumentException($"Keys must be {16} bytes long");
		}
		_tempBuffer = new byte[sectorSize];
		_decryptRead = decryptRead;
		_key1 = key1.ToArray();
		_key2 = key2.ToArray();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		int length = destination.Length;
		long sector = offset / base.SectorSize;
		if (_readTransform == null)
		{
			_readTransform = new Aes128XtsTransform(_key1, _key2, _decryptRead);
		}
		Result result = base.Read(offset, MemoryExtensions.AsSpan<byte>(_tempBuffer, 0, length));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_readTransform.TransformBlock(_tempBuffer, 0, length, (ulong)sector);
		MemoryExtensions.AsSpan<byte>(_tempBuffer, 0, length).CopyTo(destination);
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		int length = source.Length;
		long sector = offset / base.SectorSize;
		if (_writeTransform == null)
		{
			_writeTransform = new Aes128XtsTransform(_key1, _key2, !_decryptRead);
		}
		source.CopyTo(global::System.Span<byte>.op_Implicit(_tempBuffer));
		_writeTransform.TransformBlock(_tempBuffer, 0, length, (ulong)sector);
		return base.Write(offset, global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(_tempBuffer, 0, length)));
	}

	public override Result Flush()
	{
		return base.BaseStorage.Flush();
	}
}
