using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.IStorage" /> that can verify the integrity of its data by using a second <see cref="T:LibHac.Fs.IStorage" />
/// that contains hash digests of the main data.
/// </summary>
/// <remarks><para>An <see cref="T:LibHac.FsSystem.IntegrityVerificationStorage" /> consists of a data <see cref="T:LibHac.Fs.IStorage" />
/// and a hash <see cref="T:LibHac.Fs.IStorage" />. The main storage is split into blocks of a provided size and the hashes
/// of all these blocks are stored sequentially in the hash storage. Each time a data block is read its hash is
/// also read and used to verify the integrity of the main data.</para>
/// <para>An <see cref="T:LibHac.FsSystem.IntegrityVerificationStorage" /> may be writable, updating the hash storage as required
/// when written to. Writable storages have some additional features compared to read-only storages:<br />
/// If the hash for a data block is all zeros then that block is treated as if the actual data is all zeros.<br />
/// To avoid collisions in the case where a block's actual hash is all zeros, a certain bit in all writable storage
/// hashes is always set to 1.<br />
/// An optional <see cref="T:LibHac.Fs.HashSalt" /> may be provided. This salt will be added to the beginning of each block of
/// data before it is hashed.</para>
/// <para>Based on nnSdk 14.3.0 (FS 14.1.0)</para></remarks>
public class IntegrityVerificationStorage : IStorage
{
	public struct BlockHash
	{
		public Array32<byte> Hash;
	}

	public const int HashSize = 32;

	private ValueSubStorage _hashStorage;

	private ValueSubStorage _dataStorage;

	private int _verificationBlockSize;

	private int _verificationBlockOrder;

	private int _upperLayerVerificationBlockSize;

	private int _upperLayerVerificationBlockOrder;

	private IBufferManager _bufferManager;

	private Optional<HashSalt> _hashSalt;

	private bool _isRealData;

	private IHash256GeneratorFactory _hashGeneratorFactory;

	private bool _isWritable;

	private bool _allowClearedBlocks;

	public IntegrityVerificationStorage()
	{
		_hashStorage = new ValueSubStorage();
		_dataStorage = new ValueSubStorage();
	}

	public override void Dispose()
	{
		FinalizeObject();
		_dataStorage.Dispose();
		_hashStorage.Dispose();
		base.Dispose();
	}

	/// <summary>
	/// Sets the validation bit on the provided <see cref="T:LibHac.FsSystem.IntegrityVerificationStorage.BlockHash" />. The hashes of all writable blocks
	/// have a certain bit set so we can tell the difference between a cleared block and a hash of all zeros.
	/// </summary>
	/// <param name="hash">The <see cref="T:LibHac.FsSystem.IntegrityVerificationStorage.BlockHash" /> to have its validation bit set.</param>
	[MethodImpl(256)]
	private static void SetValidationBit(ref BlockHash hash)
	{
		_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array32<byte>, byte>(ref hash.Hash, 31) |= 128;
	}

	/// <summary>
	/// Checks if the provided <see cref="T:LibHac.FsSystem.IntegrityVerificationStorage.BlockHash" /> has its validation bit set. The hashes of all writable blocks
	/// have a certain bit set so we can tell the difference between a cleared block and a hash of all zeros.
	/// </summary>
	/// <param name="hash">The <see cref="T:LibHac.FsSystem.IntegrityVerificationStorage.BlockHash" /> to check.</param>
	/// <returns><see langword="true" /> if the validation bit is set; otherwise <see langword="false" />.</returns>
	[MethodImpl(256)]
	private static bool IsValidationBit(in BlockHash hash)
	{
		return (_003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array32<byte>, byte>(in hash.Hash, 31) & 0x80) != 0;
	}

	public int GetBlockSize()
	{
		return _verificationBlockSize;
	}

	public void Initialize([In][RequiresLocation] ref ValueSubStorage hashStorage, [In][RequiresLocation] ref ValueSubStorage dataStorage, int sizeVerificationBlock, int sizeUpperLayerVerificationBlock, IBufferManager bufferManager, IHash256GeneratorFactory hashGeneratorFactory, in Optional<HashSalt> hashSalt, bool isRealData, bool isWritable, bool allowClearedBlocks)
	{
		_hashStorage.Set(ref hashStorage);
		_dataStorage.Set(ref dataStorage);
		_hashGeneratorFactory = hashGeneratorFactory;
		_verificationBlockSize = sizeVerificationBlock;
		_verificationBlockOrder = BitmapUtils.ILog2((uint)sizeVerificationBlock);
		_bufferManager = bufferManager;
		sizeUpperLayerVerificationBlock = Math.Max(sizeUpperLayerVerificationBlock, 32);
		_upperLayerVerificationBlockSize = sizeUpperLayerVerificationBlock;
		_upperLayerVerificationBlockOrder = BitmapUtils.ILog2((uint)sizeUpperLayerVerificationBlock);
		_hashSalt = hashSalt;
		_isRealData = isRealData;
		_isWritable = isWritable;
		_allowClearedBlocks = allowClearedBlocks;
	}

	public void FinalizeObject()
	{
		if (_bufferManager != null)
		{
			ValueSubStorage other = new ValueSubStorage();
			try
			{
				_hashStorage.Set(ref other);
			}
			finally
			{
				((global::System.IDisposable)other).Dispose();
			}
			ValueSubStorage other2 = new ValueSubStorage();
			try
			{
				_dataStorage.Set(ref other2);
			}
			finally
			{
				((global::System.IDisposable)other2).Dispose();
			}
			_bufferManager = null;
		}
	}

	public override Result GetSize(out long size)
	{
		return _dataStorage.GetSize(out size);
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForIntegrityVerificationStorage.Log();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		Result size2 = _dataStorage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (size < offset)
		{
			return ResultFs.InvalidOffset.Log();
		}
		long totalSize = Alignment.AlignUp<long>(size, (ulong)(uint)_verificationBlockSize);
		size2 = IStorage.CheckAccessRange(offset, destination.Length, totalSize);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		int num = destination.Length;
		if (offset + num > size)
		{
			int num2 = (int)(size - offset);
			int num3 = _verificationBlockSize - (num2 & (_verificationBlockSize - 1));
			destination.Slice(num2, num3).Clear();
			num = (int)(size - offset);
		}
		size2 = _dataStorage.Read(offset, destination.Slice(0, num));
		if (size2.IsFailure())
		{
			destination.Clear();
			return size2.Log();
		}
		Result result = Result.Success;
		using UniqueRef<IHash256Generator> uniqueRef = default(UniqueRef<IHash256Generator>);
		size2 = _hashGeneratorFactory.Create(ref uniqueRef.Ref);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		int num4 = destination.Length >> _verificationBlockOrder;
		using PooledBuffer pooledBuffer = new PooledBuffer(num4 * global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>(), global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>());
		int num5 = (int)Math.Min((long)num4, (long)pooledBuffer.GetSize() / (long)(uint)global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>());
		int num6 = 0;
		while (num6 < num4)
		{
			int num7 = Math.Min(num5, num4 - num6);
			Result result2 = ReadBlockSignature(pooledBuffer.GetBuffer(), offset + (num6 << _verificationBlockOrder), num7 << _verificationBlockOrder);
			using (new ScopedThreadPriorityChanger(1, ScopedThreadPriorityChanger.Mode.Relative))
			{
				for (int i = 1; i < num7; i++)
				{
					if (!result2.IsSuccess())
					{
						break;
					}
					int num8 = num6 + i << _verificationBlockOrder;
					ref BlockHash hash = ref pooledBuffer.GetBuffer<BlockHash>()[i];
					result2 = VerifyHash(global::System.Span<byte>.op_Implicit(destination.Slice(num6)), ref hash, ref uniqueRef.Ref);
					if (ResultFs.IntegrityVerificationStorageCorrupted.Includes(result2))
					{
						destination.Slice(num8, _verificationBlockSize).Clear();
						if (!ResultFs.ClearedRealDataVerificationFailed.Includes(result2) && !_allowClearedBlocks)
						{
							result = result2;
						}
						result2 = Result.Success;
					}
				}
				if (result2.IsFailure())
				{
					destination.Clear();
					return result2;
				}
				num6 += num7;
			}
		}
		return result;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		Result result = IStorage.CheckOffsetAndSize(offset, source.Length);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _dataStorage.GetSize(out var size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (offset >= size)
		{
			return ResultFs.InvalidOffset.Log();
		}
		result = IStorage.CheckAccessRange(offset, source.Length, Alignment.AlignUp<long>(size, (ulong)(uint)_verificationBlockSize));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_ = offset + source.Length;
		int num = source.Length;
		if (offset + num > size)
		{
			num = (int)(size - offset);
			if (num == 0)
			{
				return Result.Success;
			}
		}
		int num2 = Alignment.AlignUp<int>(num, (ulong)(uint)_verificationBlockSize);
		Result result2 = Result.Success;
		int i = 0;
		int num3 = num2 >> _verificationBlockOrder;
		using (PooledBuffer pooledBuffer = new PooledBuffer(num3 * global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>(), global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>()))
		{
			int num4 = Math.Min(num3, pooledBuffer.GetSize() / global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>());
			using UniqueRef<IHash256Generator> uniqueRef = default(UniqueRef<IHash256Generator>);
			result = _hashGeneratorFactory.Create(ref uniqueRef.Ref);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			int num6;
			for (; i < num3; i += num6)
			{
				int num5 = num3 - i;
				num6 = Math.Min(num4, num5);
				using (new ScopedThreadPriorityChanger(1, ScopedThreadPriorityChanger.Mode.Relative))
				{
					for (int j = 0; j < num6; j++)
					{
						int num7 = i + j << _verificationBlockOrder;
						CalcBlockHash(out pooledBuffer.GetBuffer<BlockHash>()[j], source.Slice(num7), ref uniqueRef.Ref);
					}
				}
				result2 = WriteBlockSignature(global::System.Span<byte>.op_Implicit(pooledBuffer.GetBuffer()), offset + (i << _verificationBlockOrder), num6 << _verificationBlockOrder);
				if (result2.IsFailure())
				{
					break;
				}
			}
		}
		int num8 = Math.Min(num, i << _verificationBlockOrder);
		result = _dataStorage.Write(offset, source.Slice(0, num8));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return result2;
	}

	public override Result Flush()
	{
		Result result = _hashStorage.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _dataStorage.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		_ = 2;
		global::System.Span<byte> span;
		switch (operationId)
		{
		case OperationId.FillZero:
		{
			Result size8 = _dataStorage.GetSize(out var size7);
			if (size8.IsFailure())
			{
				return size8.Miss();
			}
			if (offset < 0 || size7 < offset)
			{
				return ResultFs.InvalidOffset.Log();
			}
			long num4 = (offset >> _verificationBlockOrder) * global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>();
			long num5 = Math.Min(size, size7 - offset) * global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>();
			int num6 = (int)Math.Min(num5, (long)(1 << _upperLayerVerificationBlockOrder + 2));
			RentedArray<byte> rentedArray2 = new RentedArray<byte>(num6);
			try
			{
				if (rentedArray2.Array == null)
				{
					return ResultFs.AllocationMemoryFailedInIntegrityVerificationStorageA.Log();
				}
				span = rentedArray2.Span;
				span.Clear();
				long num7 = num5;
				while (num7 > 0)
				{
					int num8 = (int)Math.Min(num7, (long)num6);
					ref ValueSubStorage hashStorage = ref _hashStorage;
					long offset3 = num4 + num5 - num7;
					span = rentedArray2.Span;
					size8 = hashStorage.Write(offset3, global::System.Span<byte>.op_Implicit(span.Slice(0, num8)));
					if (size8.IsFailure())
					{
						return size8.Miss();
					}
					num7 -= num8;
				}
				return Result.Success;
			}
			finally
			{
				rentedArray2.Dispose();
			}
		}
		case OperationId.DestroySignature:
		{
			Result size6 = _dataStorage.GetSize(out var size5);
			if (size6.IsFailure())
			{
				return size6.Miss();
			}
			if (offset < 0 || size5 < offset)
			{
				return ResultFs.InvalidOffset.Log();
			}
			long offset2 = (offset >> _verificationBlockOrder) * global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>();
			long num = Math.Min(size, size5 - offset) * global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>();
			RentedArray<byte> rentedArray = new RentedArray<byte>((int)num);
			try
			{
				if (rentedArray.Array == null)
				{
					return ResultFs.AllocationMemoryFailedInIntegrityVerificationStorageB.Log();
				}
				size6 = _hashStorage.Read(offset2, rentedArray.Span);
				if (size6.IsFailure())
				{
					return size6.Miss();
				}
				int num2 = 0;
				while (true)
				{
					int num3 = num2;
					span = rentedArray.Span;
					if (num3 >= span.Length)
					{
						break;
					}
					span = rentedArray.Span;
					span[num2] ^= (byte)(((long)(num2 + 1) % 32L == 0L) ? 127 : 255);
					num2++;
				}
				return _hashStorage.Write(offset2, global::System.Span<byte>.op_Implicit(rentedArray.Span));
			}
			finally
			{
				rentedArray.Dispose();
			}
		}
		case OperationId.InvalidateCache:
		{
			if (_isWritable)
			{
				return ResultFs.UnsupportedOperateRangeForWritableIntegrityVerificationStorage.Log();
			}
			Result result = _hashStorage.OperateRange(operationId, 0L, 9223372036854775807L);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _dataStorage.OperateRange(operationId, offset, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		case OperationId.QueryRange:
		{
			Result size3 = _dataStorage.GetSize(out var size2);
			if (size3.IsFailure())
			{
				return size3.Miss();
			}
			if (offset < 0 || size2 < offset)
			{
				return ResultFs.InvalidOffset.Log();
			}
			long size4 = Math.Min(size, size2 - offset);
			size3 = _dataStorage.OperateRange(outBuffer, operationId, offset, size4, inBuffer);
			if (size3.IsFailure())
			{
				return size3.Miss();
			}
			return Result.Success;
		}
		default:
			return ResultFs.UnsupportedOperateRangeForIntegrityVerificationStorage.Log();
		}
	}

	private Result ReadBlockSignature(global::System.Span<byte> destination, long offset, int size)
	{
		long num = (offset >> _verificationBlockOrder) * 32;
		long num2 = (size >> _verificationBlockOrder) * 32;
		Result size3 = _hashStorage.GetSize(out var size2);
		if (size3.IsFailure())
		{
			return size3.Miss();
		}
		if (num + num2 > size2)
		{
			return ResultFs.OutOfRange.Log();
		}
		size3 = _hashStorage.Read(num, destination.Slice(0, (int)num2));
		if (size3.IsFailure())
		{
			destination.Slice(0, (int)num2);
			return size3.Miss();
		}
		return Result.Success;
	}

	private Result WriteBlockSignature(global::System.ReadOnlySpan<byte> source, long offset, int size)
	{
		long offset2 = (offset >> _verificationBlockOrder) * 32;
		long num = (size >> _verificationBlockOrder) * 32;
		Result result = _hashStorage.Write(offset2, source.Slice(0, (int)num));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result CalcBlockHash(out BlockHash outHash, global::System.ReadOnlySpan<byte> buffer, int verificationBlockSize)
	{
		UnsafeHelpers.SkipParamInit<BlockHash>(out outHash);
		using UniqueRef<IHash256Generator> uniqueRef = default(UniqueRef<IHash256Generator>);
		Result result = _hashGeneratorFactory.Create(ref uniqueRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		CalcBlockHash(out outHash, buffer, verificationBlockSize, ref uniqueRef.Ref);
		return Result.Success;
	}

	private void CalcBlockHash(out BlockHash outHash, global::System.ReadOnlySpan<byte> buffer, ref UniqueRef<IHash256Generator> hashGenerator)
	{
		CalcBlockHash(out outHash, buffer, _verificationBlockSize, ref hashGenerator);
	}

	private void CalcBlockHash(out BlockHash outHash, global::System.ReadOnlySpan<byte> buffer, int verificationBlockSize, ref UniqueRef<IHash256Generator> hashGenerator)
	{
		UnsafeHelpers.SkipParamInit<BlockHash>(out outHash);
		if (_isWritable)
		{
			if (_hashSalt.HasValue)
			{
				hashGenerator.Get.Initialize();
				hashGenerator.Get.Update(_hashSalt.ValueRo.HashRo);
				hashGenerator.Get.Update(buffer.Slice(0, verificationBlockSize));
				hashGenerator.Get.GetHash(SpanHelpers.AsByteSpan(ref outHash));
			}
			else
			{
				_hashGeneratorFactory.GenerateHash(SpanHelpers.AsByteSpan(ref outHash), buffer.Slice(0, verificationBlockSize));
			}
			SetValidationBit(ref outHash);
		}
		else
		{
			_hashGeneratorFactory.GenerateHash(SpanHelpers.AsByteSpan(ref outHash), buffer.Slice(0, verificationBlockSize));
		}
	}

	private Result VerifyHash(global::System.ReadOnlySpan<byte> buffer, ref BlockHash hash, ref UniqueRef<IHash256Generator> hashGenerator)
	{
		if (_isWritable)
		{
			bool isCleared;
			Result result = IsCleared(out isCleared, in hash);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (isCleared)
			{
				return ResultFs.ClearedRealDataVerificationFailed.Log();
			}
		}
		CalcBlockHash(out var outHash, buffer, ref hashGenerator);
		if (!CryptoUtil.IsSameBytes(SpanHelpers.AsReadOnlyByteSpan(ref hash), SpanHelpers.AsReadOnlyByteSpan(ref outHash), global::System.Runtime.CompilerServices.Unsafe.SizeOf<BlockHash>()))
		{
			hash = default(BlockHash);
			if (_isRealData)
			{
				return ResultFs.UnclearedRealDataVerificationFailed.Log();
			}
			return ResultFs.NonRealDataVerificationFailed.Log();
		}
		return Result.Success;
	}

	private unsafe Result IsCleared(out bool isCleared, in BlockHash hash)
	{
		isCleared = false;
		if (IsValidationBit(in hash))
		{
			return Result.Success;
		}
		for (int i = 0; i < hash.Hash.Length; i++)
		{
			if (*(bool*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in hash.Hash, 32)[i])
			{
				return ResultFs.InvalidZeroHash.Log();
			}
		}
		isCleared = true;
		return Result.Success;
	}
}
