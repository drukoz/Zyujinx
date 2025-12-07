using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSystem;

/// <summary>
/// Reads and writes to an <see cref="T:LibHac.Fs.IStorage" /> that's encrypted with AES-XTS-128.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class AesXtsStorage : IStorage
{
	public static readonly int AesBlockSize = 16;

	public static readonly int KeySize = 16;

	public static readonly int IvSize = 16;

	private IStorage _baseStorage;

	private Array16<byte> _key1;

	private Array16<byte> _key2;

	private Array16<byte> _iv;

	private int _blockSize;

	private SdkMutexType _mutex;

	private SharedRef<IStorage> _baseStorageShared;

	public static void MakeAesXtsIv(global::System.Span<byte> outIv, long offset, int blockSize)
	{
		BinaryPrimitives.WriteInt64BigEndian(outIv.Slice(8), offset / blockSize);
	}

	public AesXtsStorage(IStorage baseStorage, global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, int blockSize)
	{
		_baseStorage = baseStorage;
		_blockSize = blockSize;
		_mutex = new SdkMutexType();
		key1.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _key1, 16));
		key2.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _key2, 16));
		iv.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _iv, 16));
	}

	public AesXtsStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, int blockSize)
	{
		_baseStorageShared = SharedRef<IStorage>.CreateCopy(ref baseStorage);
		_baseStorage = _baseStorageShared.Get;
		_blockSize = blockSize;
		_mutex = new SdkMutexType();
		key1.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _key1, 16));
		key2.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _key2, 16));
		iv.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _iv, 16));
	}

	public override void Dispose()
	{
		_baseStorageShared.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Flush()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result GetSize(out long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result SetSize(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
