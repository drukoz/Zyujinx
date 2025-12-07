using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Reads and writes to an <see cref="T:LibHac.Fs.IStorage" /> that's encrypted with AES-XTS-128.
/// All encryption or decryption will be done externally via a provided function.
/// This allows for using hardware decryption where the FS process doesn't has access to the actual keys.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public class AesXtsStorageExternal : IStorage
{
	public const int AesBlockSize = 16;

	public const int KeySize = 16;

	public const int IvSize = 16;

	private IStorage _baseStorage;

	private Array2<Array16<byte>> _key;

	private Array16<byte> _iv;

	private uint _blockSize;

	private CryptAesXtsFunction _encryptFunction;

	private CryptAesXtsFunction _decryptFunction;

	private SharedRef<IStorage> _baseStorageShared;

	public AesXtsStorageExternal(IStorage baseStorage, global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, uint blockSize, CryptAesXtsFunction encryptFunction, CryptAesXtsFunction decryptFunction)
	{
		_baseStorage = baseStorage;
		_blockSize = blockSize;
		_encryptFunction = encryptFunction;
		_decryptFunction = decryptFunction;
		if (key1.Length != 0)
		{
			key1.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key), 16));
		}
		if (key2.Length != 0)
		{
			key2.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key, 1), 16));
		}
		iv.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _iv, 16));
	}

	public AesXtsStorageExternal([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, uint blockSize, CryptAesXtsFunction encryptFunction, CryptAesXtsFunction decryptFunction)
		: this(baseStorage.Get, key1, key2, iv, blockSize, encryptFunction, decryptFunction)
	{
		_baseStorageShared = SharedRef<IStorage>.CreateCopy(ref baseStorage);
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
		if (_decryptFunction == null)
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (!Alignment.IsAligned<long>(offset, 16uL))
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (!Alignment.IsAligned<int>(destination.Length, 16uL))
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
			global::System.Span<byte> span = stackalloc byte[16];
			_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _iv, 16).CopyTo(span);
			Utility.AddCounter(span, (ulong)offset / (ulong)_blockSize);
			int num = 0;
			if (offset % (long)_blockSize != 0L)
			{
				int num2 = (int)(offset - Alignment.AlignDown<long>(offset, (long)_blockSize));
				int num3 = (int)Math.Min((long)destination.Length, _blockSize - num2);
				using (PooledBuffer pooledBuffer = new PooledBuffer((int)_blockSize, (int)_blockSize))
				{
					pooledBuffer.GetBuffer().Slice(0, num2).Clear();
					destination.Slice(0, num3).CopyTo(pooledBuffer.GetBuffer().Slice(num2, num3));
					global::System.Span<byte> span2 = pooledBuffer.GetBuffer().Slice(0, (int)_blockSize);
					result = _decryptFunction(span2, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key), 16), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key, 1), 16), global::System.Span<byte>.op_Implicit(span), global::System.Span<byte>.op_Implicit(span2));
					if (result.IsFailure())
					{
						return result.Miss();
					}
					pooledBuffer.GetBuffer().Slice(num2, num3).CopyTo(destination);
				}
				Utility.AddCounter(span, 1uL);
				num += num3;
			}
			global::System.Span<byte> span3 = destination.Slice(num);
			int num4 = destination.Length - num;
			while (num4 > 0)
			{
				global::System.Span<byte> span4 = span3.Slice(0, Math.Min((int)_blockSize, num4));
				result = _decryptFunction(span4, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key), 16), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key, 1), 16), global::System.Span<byte>.op_Implicit(span), global::System.Span<byte>.op_Implicit(span4));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				num4 -= span4.Length;
				span3 = span4.Slice(span4.Length);
				Utility.AddCounter(span, 1uL);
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
		if (_encryptFunction == null)
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (!Alignment.IsAligned<long>(offset, 16uL))
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (!Alignment.IsAligned<int>(source.Length, 16uL))
		{
			return ResultFs.InvalidArgument.Log();
		}
		using PooledBuffer pooledBuffer = default(PooledBuffer);
		bool flag = !PooledBufferGlobalMethods.IsDeviceAddress(source);
		if (flag)
		{
			pooledBuffer.Allocate(source.Length, (int)_blockSize);
		}
		global::System.Span<byte> span = stackalloc byte[16];
		_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _iv, 16).CopyTo(span);
		Utility.AddCounter(span, (ulong)offset / (ulong)_blockSize);
		int num = 0;
		if (offset % (long)_blockSize != 0L)
		{
			int num2 = (int)(offset - Alignment.AlignDown<long>(offset, (long)_blockSize));
			int num3 = (int)Math.Min((long)source.Length, _blockSize - num2);
			using (PooledBuffer pooledBuffer2 = new PooledBuffer((int)_blockSize, (int)_blockSize))
			{
				pooledBuffer2.GetBuffer().Slice(0, num2).Clear();
				source.Slice(0, num3).CopyTo(pooledBuffer2.GetBuffer().Slice(num2, num3));
				global::System.Span<byte> span2 = pooledBuffer2.GetBuffer().Slice(0, (int)_blockSize);
				Result result = _encryptFunction(span2, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key), 16), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key, 1), 16), global::System.Span<byte>.op_Implicit(span), global::System.Span<byte>.op_Implicit(span2));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _baseStorage.Write(offset, global::System.Span<byte>.op_Implicit(pooledBuffer2.GetBuffer().Slice(num2, num3)));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			Utility.AddCounter(span, 1uL);
			num += num3;
		}
		int num4 = source.Length - num;
		long num5 = offset + num;
		while (num4 > 0)
		{
			int num6 = (flag ? Math.Min(pooledBuffer.GetSize(), num4) : num4);
			Result result;
			using (new ScopedThreadPriorityChanger(1, ScopedThreadPriorityChanger.Mode.Relative))
			{
				int num7 = num6;
				int num8 = 0;
				while (num7 > 0)
				{
					int num9 = Math.Min(num7, (int)_blockSize);
					global::System.ReadOnlySpan<byte> readOnlySpan = source.Slice(num + num8, num9);
					global::System.Span<byte> dest = (flag ? pooledBuffer.GetBuffer().Slice(num8, num9) : SpanHelpers.CreateSpan(ref MemoryMarshal.GetReference<byte>(readOnlySpan), readOnlySpan.Length));
					result = _encryptFunction(dest, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key), 16), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array2<Array16<byte>>, Array16<byte>>(ref _key, 1), 16), global::System.Span<byte>.op_Implicit(span), readOnlySpan);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					Utility.AddCounter(span, 1uL);
					num8 += num9;
					num7 -= num9;
				}
			}
			global::System.ReadOnlySpan<byte> source2 = (flag ? global::System.Span<byte>.op_Implicit(pooledBuffer.GetBuffer().Slice(0, num6)) : source.Slice(num, num6));
			result = _baseStorage.Write(num5, source2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num5 += num6;
			num += num6;
			num4 -= num6;
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		return _baseStorage.Flush();
	}

	public override Result SetSize(long size)
	{
		return _baseStorage.SetSize(size);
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
				return Result.Success;
			}
			if (!Alignment.IsAligned<long>(offset, 16uL))
			{
				return ResultFs.InvalidArgument.Log();
			}
			if (!Alignment.IsAligned<long>(size, 16uL))
			{
				return ResultFs.InvalidArgument.Log();
			}
		}
		Result result = _baseStorage.OperateRange(outBuffer, operationId, offset, size, inBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
