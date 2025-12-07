using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.IStorage" /> that allows modifying a base storage by writing any modifications to a separate
/// "log" storage.
/// </summary>
/// <remarks><para>The storage is split into equally-sized blocks. When a block is modified for the first time,
/// a new entry containing the block's data will be added to the log. Any subsequent read/write operations
/// on that block will use the log storage entry instead of the base storage.</para>
/// <para>Log format:
/// <code>
/// s64 BlockSize;
/// Entry Entries[];
///
/// Entry {
///    s64 BaseStorageOffset;
///    u8 Data[BlockSize];
/// };
/// </code></para>
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para></remarks>
public class UnionStorage : IStorage
{
	private const long Sentinel = -1L;

	private const int LogHeaderSize = 8;

	private const int LogEntryHeaderSize = 8;

	private ValueSubStorage _baseStorage;

	private ValueSubStorage _logStorage;

	private long _blockSize;

	private byte[] _buffer;

	private int _blockCount;

	private SdkMutexType _mutex;

	public UnionStorage()
	{
		_mutex = new SdkMutexType();
	}

	public override void Dispose()
	{
		_baseStorage.Dispose();
		_logStorage.Dispose();
		_buffer = null;
		base.Dispose();
	}

	private static long GetLogSize(long blockSize)
	{
		return blockSize + 8;
	}

	private static long GetDataOffset(long logOffset)
	{
		return logOffset + 8;
	}

	private static long GetLogTailOffset(long blockSize, int blockCount)
	{
		return GetLogSize(blockSize) * blockCount + 8;
	}

	public static Result Format([In][RequiresLocation] ref ValueSubStorage storage, long blockSize)
	{
		Array2<long> buffer = default(Array2<long>);
		_003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<long>, long>(ref buffer) = blockSize;
		_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array2<long>, long>(ref buffer, 1) = -1L;
		return storage.Write(0L, SpanHelpers.AsReadOnlyByteSpan(ref buffer)).Ret();
	}

	public Result Initialize([In][RequiresLocation] ref ValueSubStorage baseStorage, [In][RequiresLocation] ref ValueSubStorage logStorage, long blockSize)
	{
		Result result = logStorage.Read(0L, SpanHelpers.AsByteSpan<long>(ref _blockSize));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (blockSize <= 1 || !BitUtil.IsPowerOfTwo<long>(blockSize) || blockSize != _blockSize)
		{
			return ResultFs.InvalidLogBlockSize.Log();
		}
		long num = 8L;
		while (true)
		{
			long reference = 0L;
			result = logStorage.Read(num, SpanHelpers.AsByteSpan<long>(ref reference));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (reference == -1)
			{
				break;
			}
			if (reference % _blockCount != 0L)
			{
				return ResultFs.InvalidLogOffset.Log();
			}
			_blockCount++;
			num += GetLogSize(_blockSize);
		}
		_baseStorage.Set(ref baseStorage);
		_logStorage.Set(ref logStorage);
		_buffer = new byte[_blockSize];
		return Result.Success;
	}

	public Result Freeze()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			long logTailOffset = GetLogTailOffset(_blockSize, _blockCount);
			long reference = -1L;
			Result result = _logStorage.Write(logTailOffset, SpanHelpers.AsReadOnlyByteSpan<long>(ref reference));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _logStorage.Flush();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Commit()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			long logTailOffset = GetLogTailOffset(_blockSize, _blockCount);
			long logSize = GetLogSize(_blockSize);
			for (long num = 8L; num < logTailOffset; num += logSize)
			{
				long reference = 0L;
				Result result = _logStorage.Read(num, SpanHelpers.AsByteSpan<long>(ref reference));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (reference == -1)
				{
					return ResultFs.UnexpectedEndOfLog.Log();
				}
				result = _logStorage.Read(GetDataOffset(num), global::System.Span<byte>.op_Implicit(_buffer));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _baseStorage.Write(reference, global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			return _baseStorage.Flush().Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.IsEmpty)
		{
			return Result.Success;
		}
		long num = 0L;
		long num2 = Alignment.AlignDown<long>(offset, _blockSize);
		long num3 = offset - num2;
		while (num < destination.Length)
		{
			long num4 = _blockSize - num3;
			long num5 = destination.Length - num;
			long num6 = Math.Min(num4, num5);
			global::System.Span<byte> destination2 = destination.Slice((int)num, (int)num6);
			Result result = FindLog(out var logFound, out var outLogOffset, num2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (logFound)
			{
				result = _logStorage.Read(GetDataOffset(outLogOffset) + num3, destination2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				result = _baseStorage.Read(num2 + num3, destination2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			num += num6;
			num2 += _blockSize;
			num3 = 0L;
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.IsEmpty)
		{
			return Result.Success;
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			long num = 0L;
			long reference = Alignment.AlignDown<long>(offset, _blockSize);
			long num2 = offset - reference;
			while (num < source.Length)
			{
				long num3 = _blockSize - num2;
				long num4 = source.Length - num;
				long num5 = Math.Min(num3, num4);
				global::System.ReadOnlySpan<byte> source2 = source.Slice((int)num, (int)num5);
				bool logFound;
				long outLogOffset;
				Result result = FindLog(out logFound, out outLogOffset, reference);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (logFound)
				{
					_logStorage.Write(GetDataOffset(outLogOffset) + num2, source2);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				else
				{
					_logStorage.Write(outLogOffset, SpanHelpers.AsReadOnlyByteSpan<long>(ref reference));
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (num5 == _blockSize)
					{
						_logStorage.Write(GetDataOffset(outLogOffset) + num2, source2);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					else
					{
						_baseStorage.Read(reference, global::System.Span<byte>.op_Implicit(_buffer));
						if (result.IsFailure())
						{
							return result.Miss();
						}
						source2.CopyTo(MemoryExtensions.AsSpan<byte>(_buffer, (int)num2, (int)num5));
						_logStorage.Write(GetDataOffset(outLogOffset), global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					_blockCount++;
				}
				num += num5;
				reference += _blockSize;
				num2 = 0L;
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public override Result Flush()
	{
		Result result = _baseStorage.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _logStorage.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result GetSize(out long size)
	{
		return _baseStorage.GetSize(out size).Ret();
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForUnionStorage.Log();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		for (long num = Alignment.AlignDown<long>(offset, _blockSize); num < offset + size; num += _blockSize)
		{
			bool logFound;
			long outLogOffset;
			Result result = FindLog(out logFound, out outLogOffset, num);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (logFound)
			{
				_logStorage.OperateRange(outBuffer, operationId, outLogOffset, _blockSize, inBuffer);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
		}
		return _baseStorage.OperateRange(outBuffer, operationId, offset, size, inBuffer).Ret();
	}

	private Result FindLog(out bool logFound, out long outLogOffset, long offsetOriginal)
	{
		outLogOffset = GetLogTailOffset(_blockSize, _blockCount);
		logFound = false;
		long logTailOffset = GetLogTailOffset(_blockSize, _blockCount);
		long logSize = GetLogSize(_blockSize);
		for (long num = 8L; num < logTailOffset; num += logSize)
		{
			long reference = 0L;
			Result result = _logStorage.Read(num, SpanHelpers.AsByteSpan<long>(ref reference));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (reference == -1)
			{
				return ResultFs.LogNotFound.Log();
			}
			if (reference == offsetOriginal)
			{
				outLogOffset = num;
				logFound = true;
				break;
			}
		}
		return Result.Success;
	}
}
