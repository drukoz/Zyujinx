using System;
using System.Buffers;
using System.Buffers.Binary;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class Aes128CtrStorage : SectorStorage
{
	private const int BlockSize = 16;

	private readonly long _counterOffset;

	private readonly Aes128CtrTransform _decryptor;

	protected readonly byte[] Counter;

	private readonly object _locker = new object();

	public Aes128CtrStorage(IStorage baseStorage, byte[] key, byte[] counter, bool leaveOpen)
		: base(baseStorage, 16, leaveOpen)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		if (key == null)
		{
			throw new NullReferenceException("key");
		}
		if (key.Length != 16)
		{
			throw new ArgumentException("key", $"Key must be {16} bytes long");
		}
		if (counter == null)
		{
			throw new NullReferenceException("counter");
		}
		if (counter.Length != 16)
		{
			throw new ArgumentException("counter", $"Counter must be {16} bytes long");
		}
		for (int i = 0; i < 8; i++)
		{
			_counterOffset |= (long)((ulong)counter[15 - i] << 4 + i * 8);
		}
		_decryptor = new Aes128CtrTransform(key, counter);
		Counter = _decryptor.Counter;
	}

	/// <summary>
	/// Creates a new AES storage
	/// </summary>
	/// <param name="baseStorage">The input <see cref="T:LibHac.Fs.IStorage" />.</param>
	/// <param name="key">The decryption key.</param>
	/// <param name="counterOffset">Offset to add to the counter.</param>
	/// <param name="counterHi">The value of the upper 64 bits of the counter. Can be null.</param>
	/// <param name="leaveOpen"><see langword="true" /> to leave the storage open after the <see cref="T:LibHac.Tools.FsSystem.Aes128CtrStorage" /> object is disposed; otherwise, <see langword="false" />.</param>
	public Aes128CtrStorage(IStorage baseStorage, byte[] key, long counterOffset, byte[] counterHi, bool leaveOpen)
		: base(baseStorage, 16, leaveOpen)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		if (key == null)
		{
			throw new NullReferenceException("key");
		}
		if (key.Length != 16)
		{
			throw new ArgumentException("key", $"Key must be {16} bytes long");
		}
		byte[] array = new byte[16];
		if (counterHi != null)
		{
			global::System.Array.Copy((global::System.Array)counterHi, (global::System.Array)array, 8);
		}
		_counterOffset = counterOffset;
		_decryptor = new Aes128CtrTransform(key, array);
		Counter = _decryptor.Counter;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		Result result = base.Read(offset, destination);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		lock (_locker)
		{
			UpdateCounter(_counterOffset + offset);
			_decryptor.TransformBlock(destination);
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		byte[] array = ArrayPool<byte>.Shared.Rent(source.Length);
		try
		{
			global::System.Span<byte> span = MemoryExtensions.AsSpan<byte>(array, 0, source.Length);
			source.CopyTo(span);
			lock (_locker)
			{
				UpdateCounter(_counterOffset + offset);
				_decryptor.TransformBlock(span);
			}
			Result result = base.Write(offset, global::System.Span<byte>.op_Implicit(span));
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(array, false);
		}
		return Result.Success;
	}

	private void UpdateCounter(long offset)
	{
		ulong num = (ulong)offset >> 4;
		for (uint num2 = 0u; num2 < 7; num2++)
		{
			Counter[16 - num2 - 1] = (byte)(num & 0xFF);
			num >>= 8;
		}
		Counter[8] = (byte)((Counter[8] & 0xF0u) | (uint)(int)(num & 0xF));
	}

	public static byte[] CreateCounter(ulong hiBytes, long offset)
	{
		byte[] array = new byte[16];
		BinaryPrimitives.WriteUInt64BigEndian(global::System.Span<byte>.op_Implicit(array), hiBytes);
		BinaryPrimitives.WriteInt64BigEndian(MemoryExtensions.AsSpan<byte>(array, 8), offset / 16);
		return array;
	}
}
