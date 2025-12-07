using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.FsSrv;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem;

public class HierarchicalIntegrityVerificationStorage : IStorage
{
	[DefaultMember("Item")]
	[NonCopyableDisposable]
	public struct HierarchicalStorageInformation : global::System.IDisposable
	{
		public enum Storage
		{
			MasterStorage,
			Layer1Storage,
			Layer2Storage,
			Layer3Storage,
			Layer4Storage,
			Layer5Storage,
			DataStorage
		}

		private ValueSubStorage[] _storages;

		public ref ValueSubStorage this[int index] => ref _storages[index];

		public HierarchicalStorageInformation([In][RequiresLocation] ref HierarchicalStorageInformation other)
		{
			_storages = new ValueSubStorage[7];
			for (int i = 0; i < _storages.Length; i++)
			{
				_storages[i] = new ValueSubStorage(ref other._storages[i]);
			}
		}

		public HierarchicalStorageInformation()
		{
			_storages = new ValueSubStorage[7];
		}

		public void Dispose()
		{
			for (int i = 0; i < _storages.Length; i++)
			{
				_storages[i].Dispose();
			}
		}

		public void SetMasterHashStorage([In][RequiresLocation] ref ValueSubStorage storage)
		{
			_storages[0].Set(ref storage);
		}

		public void SetLayer1HashStorage([In][RequiresLocation] ref ValueSubStorage storage)
		{
			_storages[1].Set(ref storage);
		}

		public void SetLayer2HashStorage([In][RequiresLocation] ref ValueSubStorage storage)
		{
			_storages[2].Set(ref storage);
		}

		public void SetLayer3HashStorage([In][RequiresLocation] ref ValueSubStorage storage)
		{
			_storages[3].Set(ref storage);
		}

		public void SetLayer4HashStorage([In][RequiresLocation] ref ValueSubStorage storage)
		{
			_storages[4].Set(ref storage);
		}

		public void SetLayer5HashStorage([In][RequiresLocation] ref ValueSubStorage storage)
		{
			_storages[5].Set(ref storage);
		}

		public void SetDataStorage([In][RequiresLocation] ref ValueSubStorage storage)
		{
			_storages[6].Set(ref storage);
		}
	}

	internal const uint IntegrityVerificationStorageMagic = 1128683081u;

	internal const uint IntegrityVerificationStorageVersion = 131072u;

	internal const uint IntegrityVerificationStorageVersionMask = 4294901760u;

	internal const int HashSize = 32;

	internal const int AccessCountMax = 5;

	private const sbyte BaseBufferLevel = 16;

	private FileSystemBufferManagerSet _bufferManagers;

	private SdkRecursiveMutex _mutex;

	private IntegrityVerificationStorage[] _integrityStorages;

	private BlockCacheBufferedStorage[] _bufferedStorages;

	private Semaphore _readSemaphore;

	private Semaphore _writeSemaphore;

	private long _dataSize;

	private int _layerCount;

	private FileSystemServer _fsServer;

	private static readonly byte[][] KeyArray = new byte[6][]
	{
		MasterKey.ToArray(),
		L1Key.ToArray(),
		L2Key.ToArray(),
		L3Key.ToArray(),
		L4Key.ToArray(),
		L5Key.ToArray()
	};

	internal TimeSpan AccessTimeout => TimeSpan.FromMilliSeconds(10L);

	/// <summary>"<c>HierarchicalIntegrityVerificationStorage::Master</c>"</summary>
	public static global::System.ReadOnlySpan<byte> MasterKey => (global::System.ReadOnlySpan<byte>)new byte[48]
	{
		72, 105, 101, 114, 97, 114, 99, 104, 105, 99,
		97, 108, 73, 110, 116, 101, 103, 114, 105, 116,
		121, 86, 101, 114, 105, 102, 105, 99, 97, 116,
		105, 111, 110, 83, 116, 111, 114, 97, 103, 101,
		58, 58, 77, 97, 115, 116, 101, 114
	};

	/// <summary>"<c>HierarchicalIntegrityVerificationStorage::L1</c>"</summary>
	public static global::System.ReadOnlySpan<byte> L1Key => (global::System.ReadOnlySpan<byte>)new byte[44]
	{
		72, 105, 101, 114, 97, 114, 99, 104, 105, 99,
		97, 108, 73, 110, 116, 101, 103, 114, 105, 116,
		121, 86, 101, 114, 105, 102, 105, 99, 97, 116,
		105, 111, 110, 83, 116, 111, 114, 97, 103, 101,
		58, 58, 76, 49
	};

	/// <summary>"<c>HierarchicalIntegrityVerificationStorage::L2</c>"</summary>
	public static global::System.ReadOnlySpan<byte> L2Key => (global::System.ReadOnlySpan<byte>)new byte[44]
	{
		72, 105, 101, 114, 97, 114, 99, 104, 105, 99,
		97, 108, 73, 110, 116, 101, 103, 114, 105, 116,
		121, 86, 101, 114, 105, 102, 105, 99, 97, 116,
		105, 111, 110, 83, 116, 111, 114, 97, 103, 101,
		58, 58, 76, 50
	};

	/// <summary>"<c>HierarchicalIntegrityVerificationStorage::L3</c>"</summary>
	public static global::System.ReadOnlySpan<byte> L3Key => (global::System.ReadOnlySpan<byte>)new byte[44]
	{
		72, 105, 101, 114, 97, 114, 99, 104, 105, 99,
		97, 108, 73, 110, 116, 101, 103, 114, 105, 116,
		121, 86, 101, 114, 105, 102, 105, 99, 97, 116,
		105, 111, 110, 83, 116, 111, 114, 97, 103, 101,
		58, 58, 76, 51
	};

	/// <summary>"<c>HierarchicalIntegrityVerificationStorage::L4</c>"</summary>
	public static global::System.ReadOnlySpan<byte> L4Key => (global::System.ReadOnlySpan<byte>)new byte[44]
	{
		72, 105, 101, 114, 97, 114, 99, 104, 105, 99,
		97, 108, 73, 110, 116, 101, 103, 114, 105, 116,
		121, 86, 101, 114, 105, 102, 105, 99, 97, 116,
		105, 111, 110, 83, 116, 111, 114, 97, 103, 101,
		58, 58, 76, 52
	};

	/// <summary>"<c>HierarchicalIntegrityVerificationStorage::L5</c>"</summary>
	public static global::System.ReadOnlySpan<byte> L5Key => (global::System.ReadOnlySpan<byte>)new byte[44]
	{
		72, 105, 101, 114, 97, 114, 99, 104, 105, 99,
		97, 108, 73, 110, 116, 101, 103, 114, 105, 116,
		121, 86, 101, 114, 105, 102, 105, 99, 97, 116,
		105, 111, 110, 83, 116, 111, 114, 97, 103, 101,
		58, 58, 76, 53
	};

	public HierarchicalIntegrityVerificationStorage(FileSystemServer fsServer)
	{
		_integrityStorages = new IntegrityVerificationStorage[6];
		_bufferedStorages = new BlockCacheBufferedStorage[6];
		_dataSize = -1L;
		_fsServer = fsServer;
	}

	public override void Dispose()
	{
		FinalizeObject();
		if (_integrityStorages != null)
		{
			IntegrityVerificationStorage[] integrityStorages = _integrityStorages;
			for (int i = 0; i < integrityStorages.Length; i++)
			{
				integrityStorages[i].Dispose();
			}
		}
		if (_bufferedStorages != null)
		{
			BlockCacheBufferedStorage[] bufferedStorages = _bufferedStorages;
			for (int i = 0; i < bufferedStorages.Length; i++)
			{
				bufferedStorages[i].Dispose();
			}
		}
		base.Dispose();
	}

	public FileSystemBufferManagerSet GetBuffers()
	{
		return _bufferManagers;
	}

	public void GetParameters(out HierarchicalIntegrityVerificationStorageControlArea.InputParam outParam)
	{
		outParam = default(HierarchicalIntegrityVerificationStorageControlArea.InputParam);
		for (int i = 0; i < _layerCount - 2; i++)
		{
			_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array6<int>, int>(ref outParam.LevelBlockSizes, 6)[i] = _integrityStorages[i].GetBlockSize();
		}
	}

	public bool IsInitialized()
	{
		return _dataSize >= 0;
	}

	public ValueSubStorage GetL1HashStorage()
	{
		return new ValueSubStorage(_bufferedStorages[_layerCount - 3], 0L, BitUtil.DivideUp<long>(_dataSize, GetL1HashVerificationBlockSize()));
	}

	public long GetL1HashVerificationBlockSize()
	{
		return _integrityStorages[_layerCount - 2].GetBlockSize();
	}

	public Result Initialize(in HierarchicalIntegrityVerificationInformation info, ref HierarchicalStorageInformation storageInfo, FileSystemBufferManagerSet buffers, IHash256GeneratorFactory hashGeneratorFactory, bool isHashSaltEnabled, SdkRecursiveMutex mutex, int maxDataCacheEntries, int maxHashCacheEntries, sbyte bufferLevel, bool isWritable, bool allowClearedBlocks)
	{
		return Initialize(in info, ref storageInfo, buffers, hashGeneratorFactory, isHashSaltEnabled, mutex, null, null, maxDataCacheEntries, maxHashCacheEntries, bufferLevel, isWritable, allowClearedBlocks);
	}

	public Result Initialize(in HierarchicalIntegrityVerificationInformation info, ref HierarchicalStorageInformation storageInfo, FileSystemBufferManagerSet buffers, IHash256GeneratorFactory hashGeneratorFactory, bool isHashSaltEnabled, SdkRecursiveMutex mutex, Semaphore readSemaphore, Semaphore writeSemaphore, int maxDataCacheEntries, int maxHashCacheEntries, sbyte bufferLevel, bool isWritable, bool allowClearedBlocks)
	{
		_layerCount = (int)info.MaxLayers;
		_bufferManagers = buffers;
		_mutex = mutex;
		_readSemaphore = readSemaphore;
		_writeSemaphore = writeSemaphore;
		Optional<HashSalt> hashSalt = default(Optional<HashSalt>);
		if (isHashSaltEnabled)
		{
			hashSalt.Set();
			HmacSha256.GenerateHmacSha256(hashSalt.Value.Hash, info.HashSalt.HashRo, global::System.ReadOnlySpan<byte>.op_Implicit(KeyArray[0]));
		}
		_integrityStorages[0] = new IntegrityVerificationStorage();
		_integrityStorages[0].Initialize(ref storageInfo[0], ref storageInfo[1], 1 << _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRefReadOnly<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers).BlockOrder, 32, _bufferManagers.Buffers[_layerCount - 2], hashGeneratorFactory, in hashSalt, isRealData: false, isWritable, allowClearedBlocks);
		_bufferedStorages[0] = new BlockCacheBufferedStorage();
		Result result = _bufferedStorages[0].Initialize(_bufferManagers.Buffers[0], _mutex, _integrityStorages[0], _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRefReadOnly<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers).Size, 1 << _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRefReadOnly<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers).BlockOrder, maxHashCacheEntries, useRealDataCache: false, 16, useKeepBurstMode: false, isWritable);
		if (!result.IsFailure())
		{
			int i;
			for (i = 0; i < _layerCount - 3; i++)
			{
				Optional<HashSalt> hashSalt2 = default(Optional<HashSalt>);
				if (isHashSaltEnabled)
				{
					hashSalt2.Set();
					HmacSha256.GenerateHmacSha256(hashSalt2.Value.Hash, info.HashSalt.HashRo, global::System.ReadOnlySpan<byte>.op_Implicit(KeyArray[i + 1]));
				}
				ValueSubStorage hashStorage = new ValueSubStorage(_bufferedStorages[i], 0L, ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i]).Size);
				try
				{
					_integrityStorages[i + 1] = new IntegrityVerificationStorage();
					_integrityStorages[i + 1].Initialize(ref hashStorage, ref storageInfo[i + 2], 1 << ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i + 1]).BlockOrder, 1 << ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i]).BlockOrder, _bufferManagers.Buffers[_layerCount - 2], hashGeneratorFactory, in hashSalt2, isRealData: false, isWritable, allowClearedBlocks);
				}
				finally
				{
					((global::System.IDisposable)hashStorage).Dispose();
				}
				_bufferedStorages[i + 1] = new BlockCacheBufferedStorage();
				result = _bufferedStorages[i + 1].Initialize(_bufferManagers.Buffers[i + 1], _mutex, _integrityStorages[i + 1], ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i + 1]).Size, 1 << ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i + 1]).BlockOrder, maxHashCacheEntries, useRealDataCache: false, (sbyte)(16 + (i + 1)), useKeepBurstMode: false, isWritable);
				if (result.IsFailure())
				{
					_integrityStorages[i + 1].FinalizeObject();
					while (i > 0)
					{
						_bufferedStorages[i].FinalizeObject();
						_integrityStorages[i].FinalizeObject();
						i--;
					}
					break;
				}
			}
			if (!result.IsFailure())
			{
				Optional<HashSalt> hashSalt3 = default(Optional<HashSalt>);
				if (isHashSaltEnabled)
				{
					hashSalt3.Set();
					HmacSha256.GenerateHmacSha256(hashSalt3.Value.Hash, info.HashSalt.HashRo, global::System.ReadOnlySpan<byte>.op_Implicit(KeyArray[i + 1]));
				}
				ValueSubStorage hashStorage2 = new ValueSubStorage(_bufferedStorages[i], 0L, ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i]).Size);
				try
				{
					_integrityStorages[i + 1] = new IntegrityVerificationStorage();
					_integrityStorages[i + 1].Initialize(ref hashStorage2, ref storageInfo[6], 1 << ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i + 1]).BlockOrder, 1 << ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i]).BlockOrder, _bufferManagers.Buffers[_layerCount - 2], hashGeneratorFactory, in hashSalt3, isRealData: true, isWritable, allowClearedBlocks);
				}
				finally
				{
					((global::System.IDisposable)hashStorage2).Dispose();
				}
				_bufferedStorages[i + 1] = new BlockCacheBufferedStorage();
				result = _bufferedStorages[i + 1].Initialize(_bufferManagers.Buffers[i + 1], _mutex, _integrityStorages[i + 1], ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i + 1]).Size, 1 << ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i + 1]).BlockOrder, maxDataCacheEntries, useRealDataCache: true, bufferLevel, useKeepBurstMode: true, isWritable);
				if (!result.IsFailure())
				{
					_dataSize = ((HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HierarchicalIntegrityVerificationLevelInformation>, HierarchicalIntegrityVerificationLevelInformation>(in info.Layers, 6)[i + 1]).Size;
					return Result.Success;
				}
				_integrityStorages[i + 1].FinalizeObject();
				while (i > 0)
				{
					_bufferedStorages[i].FinalizeObject();
					_integrityStorages[i].FinalizeObject();
					i--;
				}
			}
			_bufferedStorages[0].FinalizeObject();
		}
		_integrityStorages[0].FinalizeObject();
		_dataSize = -1L;
		_bufferManagers = null;
		_mutex = null;
		return result;
	}

	public void FinalizeObject()
	{
		if (_dataSize >= 0)
		{
			_dataSize = 0L;
			_bufferManagers = null;
			_mutex = null;
			for (int num = _layerCount - 2; num >= 0; num--)
			{
				_bufferedStorages[num].FinalizeObject();
				_integrityStorages[num].FinalizeObject();
			}
			_dataSize = -1L;
		}
	}

	public override Result GetSize(out long size)
	{
		size = _dataSize;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForHierarchicalIntegrityVerificationStorage.Log();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		ref HierarchicalIntegrityVerificationStorageGlobals hierarchicalIntegrityVerificationStorage = ref _fsServer.Globals.HierarchicalIntegrityVerificationStorage;
		_readSemaphore?.Acquire();
		try
		{
			if (!hierarchicalIntegrityVerificationStorage.GlobalReadSemaphore.TimedAcquire(AccessTimeout))
			{
				for (int num = _layerCount - 2; num >= 0; num--)
				{
					Result result = _bufferedStorages[num].Flush();
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				hierarchicalIntegrityVerificationStorage.GlobalReadSemaphore.Acquire();
			}
			try
			{
				Result result2 = _bufferedStorages[_layerCount - 2].Read(offset, destination);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				return Result.Success;
			}
			finally
			{
				hierarchicalIntegrityVerificationStorage.GlobalReadSemaphore.Release();
			}
		}
		finally
		{
			_readSemaphore?.Release();
		}
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		ref HierarchicalIntegrityVerificationStorageGlobals hierarchicalIntegrityVerificationStorage = ref _fsServer.Globals.HierarchicalIntegrityVerificationStorage;
		_writeSemaphore?.Acquire();
		try
		{
			if (!hierarchicalIntegrityVerificationStorage.GlobalWriteSemaphore.TimedAcquire(AccessTimeout))
			{
				for (int num = _layerCount - 2; num >= 0; num--)
				{
					Result result = _bufferedStorages[num].Flush();
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				hierarchicalIntegrityVerificationStorage.GlobalWriteSemaphore.Acquire();
			}
			try
			{
				Result result2 = _bufferedStorages[_layerCount - 2].Write(offset, source);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				return Result.Success;
			}
			finally
			{
				hierarchicalIntegrityVerificationStorage.GlobalWriteSemaphore.Release();
			}
		}
		finally
		{
			_writeSemaphore?.Release();
		}
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.FillZero:
		case OperationId.DestroySignature:
		{
			Result result2 = _bufferedStorages[_layerCount - 2].OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
		case OperationId.InvalidateCache:
		case OperationId.QueryRange:
		{
			Result result = _bufferedStorages[_layerCount - 2].OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		default:
			return ResultFs.UnsupportedOperateRangeForHierarchicalIntegrityVerificationStorage.Log();
		}
	}

	public Result Commit()
	{
		for (int num = _layerCount - 2; num >= 0; num--)
		{
			Result result = _bufferedStorages[num].Commit();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	public Result OnRollback()
	{
		for (int num = _layerCount - 2; num >= 0; num--)
		{
			Result result = _bufferedStorages[num].OnRollback();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	public static void SetGenerateRandomFunction(FileSystemServer fsServer, RandomDataGenerator function)
	{
		fsServer.Globals.HierarchicalIntegrityVerificationStorage.GenerateRandom = function;
	}

	public static sbyte GetDefaultDataCacheBufferLevel(int maxLayers)
	{
		return (sbyte)(16 + maxLayers - 2);
	}
}
