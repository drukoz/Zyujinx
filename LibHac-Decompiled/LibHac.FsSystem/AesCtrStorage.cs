using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Reads and writes to an <see cref="T:LibHac.Fs.IStorage" /> that's encrypted with AES-CTR-128.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class AesCtrStorage : IStorage
{
	public static readonly int BlockSize = 16;

	public static readonly int KeySize = 16;

	public static readonly int IvSize = 16;

	private IStorage _baseStorage;

	private Array16<byte> _key;

	private Array16<byte> _iv;

	private SharedRef<IStorage> _baseStorageShared;

	public static void MakeIv(global::System.Span<byte> outIv, ulong upperIv, long offset)
	{
		BinaryPrimitives.WriteUInt64BigEndian(outIv, upperIv);
		BinaryPrimitives.WriteInt64BigEndian(outIv.Slice(8), offset / BlockSize);
	}

	public AesCtrStorage(IStorage baseStorage, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv)
	{
		_baseStorage = baseStorage;
		key.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _key, 16));
		iv.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _iv, 16));
	}

	public AesCtrStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv)
	{
		_baseStorage = baseStorage.Get;
		_baseStorageShared = SharedRef<IStorage>.CreateCopy(ref baseStorage);
		key.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _key, 16));
		iv.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _iv, 16));
	}

	public override void Dispose()
	{
		_baseStorageShared.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		if (!Alignment.IsAligned<long>(offset, (ulong)(uint)BlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (!Alignment.IsAligned<int>(destination.Length, (ulong)(uint)BlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		Result result = _baseStorage.Read(offset, destination);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using (new ScopedThreadPriorityChanger(1, ScopedThreadPriorityChanger.Mode.Relative))
		{
			Array16<byte> buffer = _iv;
			Utility.AddCounter(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref buffer, 16), (ulong)offset / (ulong)(uint)BlockSize);
			if (Aes.DecryptCtr128(global::System.Span<byte>.op_Implicit(destination), destination, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _key, 16), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in buffer, 16)) != destination.Length)
			{
				return ResultFs.UnexpectedInAesCtrStorageA.Log();
			}
			return Result.Success;
		}
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		if (!Alignment.IsAligned<long>(offset, (ulong)(uint)BlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (!Alignment.IsAligned<int>(source.Length, (ulong)(uint)BlockSize))
		{
			return ResultFs.InvalidArgument.Log();
		}
		using PooledBuffer pooledBuffer = default(PooledBuffer);
		bool flag = PooledBufferGlobalMethods.IsDeviceAddress(source);
		if (flag)
		{
			pooledBuffer.Allocate(source.Length, BlockSize);
		}
		Array16<byte> buffer = default(Array16<byte>);
		Utility.AddCounter(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref buffer, 16), (ulong)offset / (ulong)(uint)BlockSize);
		int num = source.Length;
		int num2 = 0;
		while (num > 0)
		{
			int num3 = (flag ? Math.Max(pooledBuffer.GetSize(), num) : num);
			global::System.Span<byte> span = (flag ? pooledBuffer.GetBuffer().Slice(0, num3) : SpanHelpers.CreateSpan(ref MemoryMarshal.GetReference<byte>(source), source.Length).Slice(0, num3));
			using (new ScopedThreadPriorityChanger(1, ScopedThreadPriorityChanger.Mode.Relative))
			{
				if (Aes.EncryptCtr128(source.Slice(num2, num3), span, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _key, 16), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _iv, 16)) != num3)
				{
					return ResultFs.UnexpectedInAesCtrStorageA.Log();
				}
			}
			Result result = _baseStorage.Write(offset + num2, global::System.Span<byte>.op_Implicit(span));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num3;
			num -= num3;
			if (num > 0)
			{
				Utility.AddCounter(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref buffer, 16), (uint)num3 / (uint)BlockSize);
			}
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		return _baseStorage.Flush();
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForAesCtrStorage.Log();
	}

	public override Result GetSize(out long size)
	{
		return _baseStorage.GetSize(out size);
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if (operationId != OperationId.InvalidateCache)
		{
			if (size == 0L)
			{
				if (operationId == OperationId.QueryRange)
				{
					if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
					{
						return ResultFs.InvalidSize.Log();
					}
					global::System.Runtime.CompilerServices.Unsafe.As<byte, QueryRangeInfo>(ref MemoryMarshal.GetReference<byte>(outBuffer)).Clear();
				}
				return Result.Success;
			}
			if (!Alignment.IsAligned<long>(offset, (ulong)(uint)BlockSize))
			{
				return ResultFs.InvalidArgument.Log();
			}
			if (!Alignment.IsAligned<long>(size, (ulong)(uint)BlockSize))
			{
				return ResultFs.InvalidArgument.Log();
			}
		}
		if (operationId == OperationId.QueryRange)
		{
			if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
			{
				return ResultFs.InvalidSize.Log();
			}
			ref QueryRangeInfo reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, QueryRangeInfo>(ref MemoryMarshal.GetReference<byte>(outBuffer));
			Result result = _baseStorage.OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			QueryRangeInfo other = default(QueryRangeInfo);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<QueryRangeInfo>(ref other);
			other.Clear();
			other.AesCtrKeyType = 1;
			reference.Merge(in other);
		}
		else
		{
			Result result2 = _baseStorage.OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
		}
		return Result.Success;
	}
}
