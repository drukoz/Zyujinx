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
/// Reads from an <see cref="T:LibHac.Fs.IStorage" /> encrypted with AES-CTR-128 using a table of counters.
/// </summary>
/// <remarks><para>The base data used for this storage comes with a table of ranges and counter values that are used
/// to decrypt each range. This encryption scheme is used for encrypting content updates so that no counter values
/// are ever reused.</para>
/// <para>Based on nnSdk 14.3.0 (FS 14.1.0)</para></remarks>
public class AesCtrCounterExtendedStorage : IStorage
{
	public delegate Result DecryptFunction(global::System.Span<byte> destination, int index, int generation, global::System.ReadOnlySpan<byte> encryptedKey, global::System.ReadOnlySpan<byte> iv, global::System.ReadOnlySpan<byte> source);

	public interface IDecryptor : global::System.IDisposable
	{
		Result Decrypt(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> encryptedKey, global::System.ReadOnlySpan<byte> iv);

		bool HasExternalDecryptionKey();
	}

	public struct Entry
	{
		public enum Encryption : byte
		{
			Encrypted,
			NotEncrypted
		}

		public Array8<byte> Offset;

		public Encryption EncryptionValue;

		public Array3<byte> Reserved;

		public int Generation;

		public void SetOffset(long value)
		{
			BinaryPrimitives.WriteInt64LittleEndian(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array8<byte>, byte>(ref Offset, 8), value);
		}

		public readonly long GetOffset()
		{
			return BinaryPrimitives.ReadInt64LittleEndian(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array8<byte>, byte>(in Offset, 8));
		}
	}

	private class ExternalDecryptor : IDecryptor, global::System.IDisposable
	{
		private DecryptFunction _decryptFunction;

		private int _keyIndex;

		private int _keyGeneration;

		public ExternalDecryptor(DecryptFunction decryptFunction, int keyIndex, int keyGeneration)
		{
			_decryptFunction = decryptFunction;
			_keyIndex = keyIndex;
			_keyGeneration = keyGeneration;
		}

		public void Dispose()
		{
		}

		public Result Decrypt(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> encryptedKey, global::System.ReadOnlySpan<byte> iv)
		{
			Array16<byte> buffer = default(Array16<byte>);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array16<byte>>(ref buffer);
			iv.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref buffer, 16));
			int num = destination.Length;
			int num2 = 0;
			using PooledBuffer pooledBuffer = default(PooledBuffer);
			pooledBuffer.AllocateParticularlyLarge(destination.Length, BlockSize);
			while (num > 0)
			{
				int num3 = Math.Min(pooledBuffer.GetSize(), num);
				global::System.Span<byte> span = destination.Slice(num2, num3);
				global::System.Span<byte> destination2 = pooledBuffer.GetBuffer().Slice(0, num3);
				Result result = _decryptFunction(destination2, _keyIndex, _keyGeneration, encryptedKey, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in buffer, 16), global::System.Span<byte>.op_Implicit(span));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				destination2.CopyTo(span);
				num2 += num3;
				num -= num3;
				if (num > 0)
				{
					Utility.AddCounter(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref buffer, 16), (uint)num3 / (uint)BlockSize);
				}
			}
			return Result.Success;
		}

		public bool HasExternalDecryptionKey()
		{
			return _keyIndex < 0;
		}
	}

	private class SoftwareDecryptor : IDecryptor, global::System.IDisposable
	{
		public void Dispose()
		{
		}

		public Result Decrypt(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv)
		{
			Aes.DecryptCtr128(global::System.Span<byte>.op_Implicit(destination), destination, key, iv);
			return Result.Success;
		}

		public bool HasExternalDecryptionKey()
		{
			return false;
		}
	}

	public static readonly int BlockSize = 16;

	public static readonly int KeySize = 16;

	public static readonly int IvSize = 16;

	public static readonly int NodeSize = 16384;

	private BucketTree _table;

	private ValueSubStorage _dataStorage;

	private Array16<byte> _key;

	private uint _secureValue;

	private long _counterOffset;

	private UniqueRef<IDecryptor> _decryptor;

	public static long QueryHeaderStorageSize()
	{
		return BucketTree.QueryHeaderStorageSize();
	}

	public static long QueryNodeStorageSize(int entryCount)
	{
		return BucketTree.QueryNodeStorageSize(NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
	}

	public static long QueryEntryStorageSize(int entryCount)
	{
		return BucketTree.QueryEntryStorageSize(NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
	}

	public static Result CreateExternalDecryptor(ref UniqueRef<IDecryptor> outDecryptor, DecryptFunction decryptFunction, int keyIndex, int keyGeneration)
	{
		using UniqueRef<IDecryptor> uniqueRef = new UniqueRef<IDecryptor>(new ExternalDecryptor(decryptFunction, keyIndex, keyGeneration));
		if (!uniqueRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInAesCtrCounterExtendedStorageA.Log();
		}
		outDecryptor.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	public static Result CreateSoftwareDecryptor(ref UniqueRef<IDecryptor> outDecryptor)
	{
		using UniqueRef<IDecryptor> uniqueRef = new UniqueRef<IDecryptor>(new SoftwareDecryptor());
		if (!uniqueRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInAesCtrCounterExtendedStorageA.Log();
		}
		outDecryptor.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	public AesCtrCounterExtendedStorage()
	{
		_table = new BucketTree();
	}

	public override void Dispose()
	{
		FinalizeObject();
		_decryptor.Destroy();
		_dataStorage.Dispose();
		_table.Dispose();
		base.Dispose();
	}

	public bool IsInitialized()
	{
		return _table.IsInitialized();
	}

	private Result Initialize(MemoryResource allocator, global::System.ReadOnlySpan<byte> key, uint secureValue, [In][RequiresLocation] ref ValueSubStorage dataStorage, [In][RequiresLocation] ref ValueSubStorage tableStorage)
	{
		BucketTree.Header reference = default(BucketTree.Header);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<BucketTree.Header>(ref reference);
		Result result = tableStorage.Read(0L, SpanHelpers.AsByteSpan(ref reference));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = reference.Verify();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long num = QueryNodeStorageSize(reference.EntryCount);
		long num2 = QueryEntryStorageSize(reference.EntryCount);
		long num3 = QueryHeaderStorageSize();
		long offset = num3 + num;
		using UniqueRef<IDecryptor> uniqueRef = default(UniqueRef<IDecryptor>);
		result = CreateSoftwareDecryptor(ref uniqueRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = tableStorage.GetSize(out var size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (num3 + num + num2 > size)
		{
			return ResultFs.InvalidAesCtrCounterExtendedMetaStorageSize.Log();
		}
		ValueSubStorage entryStorage = new ValueSubStorage(ref tableStorage, offset, num2);
		try
		{
			ValueSubStorage nodeStorage = new ValueSubStorage(ref tableStorage, num3, num);
			try
			{
				return Initialize(allocator, key, secureValue, 0L, ref dataStorage, ref nodeStorage, ref entryStorage, reference.EntryCount, ref uniqueRef.Ref);
			}
			finally
			{
				((global::System.IDisposable)nodeStorage).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)entryStorage).Dispose();
		}
	}

	public Result Initialize(MemoryResource allocator, global::System.ReadOnlySpan<byte> key, uint secureValue, long counterOffset, [In][RequiresLocation] ref ValueSubStorage dataStorage, [In][RequiresLocation] ref ValueSubStorage nodeStorage, [In][RequiresLocation] ref ValueSubStorage entryStorage, int entryCount, ref UniqueRef<IDecryptor> decryptor)
	{
		Result result;
		if (entryCount > 0)
		{
			result = _table.Initialize(allocator, ref nodeStorage, ref entryStorage, NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else
		{
			_table.Initialize(NodeSize, 0L);
		}
		result = dataStorage.GetSize(out var size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _table.GetOffsets(out var offsets);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (offsets.EndOffset > size)
		{
			return ResultFs.InvalidAesCtrCounterExtendedDataStorageSize.Log();
		}
		_dataStorage.Set(ref dataStorage);
		key.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _key, 16));
		_secureValue = secureValue;
		_counterOffset = counterOffset;
		_decryptor.Set(ref decryptor);
		return Result.Success;
	}

	public void FinalizeObject()
	{
		if (IsInitialized())
		{
			_table.FinalizeObject();
			ValueSubStorage other = new ValueSubStorage();
			try
			{
				_dataStorage.Set(ref other);
			}
			finally
			{
				((global::System.IDisposable)other).Dispose();
			}
		}
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		if (!Alignment.IsAligned<long>(offset, (ulong)(uint)BlockSize))
		{
			return ResultFs.InvalidOffset.Log();
		}
		if (!Alignment.IsAligned<int>(destination.Length, (ulong)(uint)BlockSize))
		{
			return ResultFs.InvalidSize.Log();
		}
		Result offsets2 = _table.GetOffsets(out var offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		if (!offsets.IsInclude(offset, destination.Length))
		{
			return ResultFs.OutOfRange.Log();
		}
		offsets2 = _dataStorage.Read(offset, destination);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		using (new ScopedThreadPriorityChanger(1, ScopedThreadPriorityChanger.Mode.Relative))
		{
			using BucketTree.Visitor visitor = new BucketTree.Visitor();
			offsets2 = _table.Find(ref visitor.Ref, offset);
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
			long offset2 = visitor.Get<Entry>().GetOffset();
			if (!Alignment.IsAligned<long>(offset2, (ulong)(uint)BlockSize) || offset2 < 0 || !offsets.IsInclude(offset2))
			{
				return ResultFs.InvalidAesCtrCounterExtendedEntryOffset.Log();
			}
			global::System.Span<byte> span = destination;
			long num = offset;
			long num2 = offset + destination.Length;
			Array16<byte> buffer = default(Array16<byte>);
			while (num < num2)
			{
				Entry entry = visitor.Get<Entry>();
				long offset3 = entry.GetOffset();
				if (offset3 > num)
				{
					return ResultFs.InvalidAesCtrCounterExtendedEntryOffset.Log();
				}
				long num3;
				if (visitor.CanMoveNext())
				{
					offsets2 = visitor.MoveNext();
					if (offsets2.IsFailure())
					{
						return offsets2.Miss();
					}
					num3 = visitor.Get<Entry>().GetOffset();
					if (!offsets.IsInclude(num3))
					{
						return ResultFs.InvalidAesCtrCounterExtendedEntryOffset.Log();
					}
				}
				else
				{
					num3 = offsets.EndOffset;
				}
				if (!Alignment.IsAligned<ulong>((ulong)num3, (ulong)(uint)BlockSize) || num >= num3)
				{
					return ResultFs.InvalidAesCtrCounterExtendedEntryOffset.Log();
				}
				long num4 = num - offset3;
				long num5 = num3 - num;
				Math.Min(num2 - num, num5);
				if (entry.EncryptionValue == Entry.Encryption.Encrypted)
				{
					long offset4 = _counterOffset + offset3 + num4;
					NcaAesCtrUpperIv ncaAesCtrUpperIv = default(NcaAesCtrUpperIv);
					ncaAesCtrUpperIv.Generation = (uint)entry.Generation;
					ncaAesCtrUpperIv.SecureValue = _secureValue;
					NcaAesCtrUpperIv ncaAesCtrUpperIv2 = ncaAesCtrUpperIv;
					global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array16<byte>>(ref buffer);
					AesCtrStorage.MakeIv(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref buffer, 16), ncaAesCtrUpperIv2.Value, offset4);
					offsets2 = _decryptor.Get.Decrypt(span.Slice(0, (int)num5), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _key, 16), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in buffer, 16));
					if (offsets2.IsFailure())
					{
						return offsets2.Miss();
					}
				}
				span = span.Slice((int)num5);
				num -= num5;
			}
			return Result.Success;
		}
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return ResultFs.UnsupportedWriteForAesCtrCounterExtendedStorage.Log();
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		BucketTree.Offsets offsets;
		Result offsets2 = _table.GetOffsets(out offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		size = offsets.EndOffset;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForAesCtrCounterExtendedStorage.Log();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
		{
			Result result = _table.InvalidateCache();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _dataStorage.OperateRange(OperationId.InvalidateCache, 0L, 9223372036854775807L);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		case OperationId.QueryRange:
		{
			if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
			{
				return ResultFs.InvalidSize.Log();
			}
			ref QueryRangeInfo reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, QueryRangeInfo>(ref MemoryMarshal.GetReference<byte>(outBuffer));
			if (size == 0L)
			{
				reference.Clear();
				return Result.Success;
			}
			if (!Alignment.IsAligned<long>(offset, (ulong)(uint)BlockSize))
			{
				return ResultFs.InvalidOffset.Log();
			}
			if (!Alignment.IsAligned<long>(size, (ulong)(uint)BlockSize))
			{
				return ResultFs.InvalidSize.Log();
			}
			Result offsets2 = _table.GetOffsets(out var offsets);
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
			if (!offsets.IsInclude(offset, size))
			{
				return ResultFs.OutOfRange.Log();
			}
			offsets2 = _dataStorage.OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
			QueryRangeInfo other = default(QueryRangeInfo);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<QueryRangeInfo>(ref other);
			other.Clear();
			other.AesCtrKeyType = (_decryptor.Get.HasExternalDecryptionKey() ? 4 : 2);
			reference.Merge(in other);
			return Result.Success;
		}
		default:
			return ResultFs.UnsupportedOperateRangeForAesCtrCounterExtendedStorage.Log();
		}
	}
}
