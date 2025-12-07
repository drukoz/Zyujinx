using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem.Buffers;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem.Save;

/// <summary>
/// Provides access to a <see cref="T:LibHac.FsSystem.Save.JournalIntegritySaveDataFileSystem" />. Abstracts some operations such as expansion,
/// and retries operations if buffer allocation fails.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class JournalIntegritySaveDataFileSystemDriver : ProxyFileSystemWithRetryingBufferAllocation, IInternalStorageFileSystem
{
	private ValueSubStorage _baseStorage;

	private SdkRecursiveMutex _mutex;

	private IBufferManager _bufferManager;

	private FileSystemBufferManagerSet _bufferManagerSet;

	private JournalIntegritySaveDataFileSystem _fileSystem;

	public JournalIntegritySaveDataFileSystemDriver()
	{
		_baseStorage = new ValueSubStorage();
		_mutex = new SdkRecursiveMutex();
		_fileSystem = new JournalIntegritySaveDataFileSystem();
	}

	public override void Dispose()
	{
		FinalizeObject();
		_fileSystem.Dispose();
		_baseStorage.Dispose();
		base.Dispose();
	}

	public static Result QueryDataBlockCount(out uint outCountDataBlock, long blockSize, long totalSize, long journalSize, int countExpandMax, uint version)
	{
		outCountDataBlock = 0u;
		uint num = 0u;
		uint num2 = (uint)(totalSize / blockSize);
		uint countJournalBlock = (uint)(journalSize / blockSize);
		int num3 = 32;
		while (num2 != num && num3-- != 0)
		{
			uint num4 = (num2 + num) / 2u;
			long outSizeTotal;
			Result result = QueryTotalSize(out outSizeTotal, blockSize, num4, countJournalBlock, countExpandMax, version);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (outSizeTotal > totalSize)
			{
				num2 = num4;
			}
			else
			{
				num = num4;
			}
			if (num2 - num <= 1 && num4 == num)
			{
				break;
			}
		}
		long outSizeTotal2;
		Result result2 = QueryTotalSize(out outSizeTotal2, blockSize, num, countJournalBlock, countExpandMax, version);
		if (result2.IsFailure())
		{
			return result2.Miss();
		}
		if (outSizeTotal2 > totalSize)
		{
			return ResultFs.UsableSpaceNotEnough.Log();
		}
		outCountDataBlock = num;
		return Result.Success;
	}

	public static Result QueryTotalSize(out long outSizeTotal, long blockSize, uint countAvailableBlock, uint countJournalBlock, int countExpandMax, uint version)
	{
		return JournalIntegritySaveDataFileSystem.QuerySize(out outSizeTotal, blockSize, countAvailableBlock, countJournalBlock, countExpandMax, version).Ret();
	}

	public static Result Format(in ValueSubStorage saveFileStorage, long blockSize, uint blockCount, uint journalBlockCount, int countExpandMax, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, Optional<HashSalt> hashSalt, RandomDataGenerator encryptionKeyGenerator, uint version)
	{
		ValueSubStorage tempSaveFileStorage = new ValueSubStorage(ref saveFileStorage);
		SdkRecursiveMutex locker;
		FileSystemBufferManagerSet bufferManagerSet;
		try
		{
			locker = new SdkRecursiveMutex();
			bufferManagerSet = new FileSystemBufferManagerSet();
			for (int i = 0; i < bufferManagerSet.Buffers.Length; i++)
			{
				bufferManagerSet.Buffers[i] = bufferManager;
			}
			return BufferManagerUtility.DoContinuouslyUntilBufferIsAllocated(FormatImpl, "Format").Ret();
		}
		finally
		{
			((global::System.IDisposable)tempSaveFileStorage).Dispose();
		}
		Result FormatImpl()
		{
			using (new ScopedBufferManagerContextRegistration())
			{
				return JournalIntegritySaveDataFileSystem.Format(in tempSaveFileStorage, blockSize, blockCount, journalBlockCount, countExpandMax, bufferManagerSet, bufferManager, locker, macGenerator, hashGeneratorFactorySelector, hashSalt, encryptionKeyGenerator, version).Ret();
			}
		}
	}

	public static long QueryExpandLogSize(long blockSize, uint availableBlockCount, uint journalBlockCount)
	{
		return BitUtil.DivideUp<long>(((long)journalBlockCount + (long)availableBlockCount) * blockSize, 33554432L) * 65536 + 1048576;
	}

	public static Result OperateExpand(in ValueSubStorage baseStorage, in ValueSubStorage logStorage, long blockSize, uint availableBlockCount, uint journalBlockCount, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		ValueSubStorage tempBaseStorage = new ValueSubStorage(ref baseStorage);
		ValueSubStorage tempLogStorage;
		SdkRecursiveMutex locker;
		try
		{
			tempLogStorage = new ValueSubStorage(ref logStorage);
			try
			{
				locker = new SdkRecursiveMutex();
				return BufferManagerUtility.DoContinuouslyUntilBufferIsAllocated(OperateImpl, "OperateExpand").Ret();
			}
			finally
			{
				((global::System.IDisposable)tempLogStorage).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)tempBaseStorage).Dispose();
		}
		Result OperateImpl()
		{
			using (new ScopedBufferManagerContextRegistration())
			{
				using UnionStorage unionStorage = new UnionStorage();
				Result size2 = tempLogStorage.GetSize(out var size);
				if (!size2.IsFailure())
				{
					using BufferedStorage bufferedStorage = new BufferedStorage();
					size2 = bufferedStorage.Initialize(ref tempLogStorage, bufferManager, (int)blockSize, 2);
					if (!size2.IsFailure())
					{
						ValueSubStorage storage = new ValueSubStorage(bufferedStorage, 0L, size);
						try
						{
							size2 = UnionStorage.Format(ref storage, blockSize);
							if (size2.IsFailure())
							{
								return size2.Miss();
							}
							size2 = unionStorage.Initialize(ref tempBaseStorage, ref storage, blockSize);
							if (size2.IsFailure())
							{
								return size2.Miss();
							}
							size2 = unionStorage.GetSize(out var size3);
							if (!size2.IsFailure())
							{
								ValueSubStorage saveImageStorage = new ValueSubStorage(unionStorage, 0L, size3);
								try
								{
									size2 = JournalIntegritySaveDataFileSystem.Expand(in saveImageStorage, availableBlockCount, journalBlockCount, bufferManager, locker, macGenerator, hashGeneratorFactorySelector, minimumVersion);
									if (size2.IsFailure())
									{
										return size2.Miss();
									}
									size2 = unionStorage.Freeze();
									if (size2.IsFailure())
									{
										return size2.Miss();
									}
									size2 = unionStorage.Flush();
									if (size2.IsFailure())
									{
										return size2.Miss();
									}
									return Result.Success;
								}
								finally
								{
									((global::System.IDisposable)saveImageStorage).Dispose();
								}
							}
							return size2.Miss();
						}
						finally
						{
							((global::System.IDisposable)storage).Dispose();
						}
					}
					return size2.Miss();
				}
				return size2.Miss();
			}
		}
	}

	public static Result CommitExpand(in ValueSubStorage baseStorage, in ValueSubStorage logStorage, long blockSize, IBufferManager bufferManager)
	{
		ValueSubStorage tempBaseStorage = new ValueSubStorage(ref baseStorage);
		ValueSubStorage tempLogStorage;
		try
		{
			tempLogStorage = new ValueSubStorage(ref logStorage);
			try
			{
				return BufferManagerUtility.DoContinuouslyUntilBufferIsAllocated(CommitImpl, "CommitExpand").Ret();
			}
			finally
			{
				((global::System.IDisposable)tempLogStorage).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)tempBaseStorage).Dispose();
		}
		Result CommitImpl()
		{
			using (new ScopedBufferManagerContextRegistration())
			{
				using UnionStorage unionStorage = new UnionStorage();
				Result size2 = tempBaseStorage.GetSize(out var size);
				if (!size2.IsFailure())
				{
					using BufferedStorage bufferedStorage = new BufferedStorage();
					size2 = bufferedStorage.Initialize(ref tempBaseStorage, bufferManager, (int)blockSize, 16);
					if (size2.IsFailure())
					{
						return size2.Miss();
					}
					size2 = tempLogStorage.GetSize(out var size3);
					if (!size2.IsFailure())
					{
						using BufferedStorage baseStorage3 = new BufferedStorage();
						size2 = bufferedStorage.Initialize(ref tempLogStorage, bufferManager, (int)blockSize, 2);
						if (!size2.IsFailure())
						{
							ValueSubStorage baseStorage2 = new ValueSubStorage(bufferedStorage, 0L, size);
							try
							{
								ValueSubStorage logStorage2 = new ValueSubStorage(baseStorage3, 0L, size3);
								try
								{
									size2 = unionStorage.Initialize(ref baseStorage2, ref logStorage2, blockSize);
									if (size2.IsFailure())
									{
										return size2.Miss();
									}
									size2 = unionStorage.Commit();
									if (size2.IsFailure())
									{
										return size2.Miss();
									}
									size2 = unionStorage.Flush();
									if (size2.IsFailure())
									{
										return size2.Miss();
									}
									return Result.Success;
								}
								finally
								{
									((global::System.IDisposable)logStorage2).Dispose();
								}
							}
							finally
							{
								((global::System.IDisposable)baseStorage2).Dispose();
							}
						}
						return size2.Miss();
					}
					return size2.Miss();
				}
				return size2.Miss();
			}
		}
	}

	public static Result ReadExtraData(out JournalIntegritySaveDataFileSystem.ExtraData outData, in ValueSubStorage saveImageStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		UnsafeHelpers.SkipParamInit<JournalIntegritySaveDataFileSystem.ExtraData>(out outData);
		ValueSubStorage tempSaveImageStorage = new ValueSubStorage(ref saveImageStorage);
		JournalIntegritySaveDataFileSystem.ExtraData extraData;
		Result result;
		try
		{
			extraData = default(JournalIntegritySaveDataFileSystem.ExtraData);
			result = BufferManagerUtility.DoContinuouslyUntilBufferIsAllocated(ReadExtraDataImpl, "ReadExtraData");
			Result result2 = result.Ret();
			if (result2.IsFailure())
			{
				result = result2.Miss();
			}
			else
			{
				outData = extraData;
				result = Result.Success;
			}
		}
		finally
		{
			((global::System.IDisposable)tempSaveImageStorage).Dispose();
		}
		return result;
		Result ReadExtraDataImpl()
		{
			using (new ScopedBufferManagerContextRegistration())
			{
				return JournalIntegritySaveDataFileSystem.ReadExtraData(out extraData, in tempSaveImageStorage, bufferManager, macGenerator, hashGeneratorFactorySelector, minimumVersion).Ret();
			}
		}
	}

	public Result Initialize(in ValueSubStorage baseStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		_baseStorage.Set(ref baseStorage);
		_bufferManager = bufferManager;
		_bufferManagerSet = new FileSystemBufferManagerSet();
		for (int i = 0; i < _bufferManagerSet.Buffers.Length; i++)
		{
			_bufferManagerSet.Buffers[i] = bufferManager;
		}
		using (new ScopedBufferManagerContextRegistration())
		{
			BufferManagerUtility.EnableBlockingBufferManagerAllocation();
			Result result = _fileSystem.Initialize(in _baseStorage, _bufferManagerSet, _bufferManager, _mutex, macGenerator, hashGeneratorFactorySelector, minimumVersion);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Initialize(_fileSystem);
			return Result.Success;
		}
	}

	public new void FinalizeObject()
	{
		using (new ScopedBufferManagerContextRegistration())
		{
			BufferManagerUtility.EnableBlockingBufferManagerAllocation();
			_fileSystem.FinalizeObject();
			base.FinalizeObject();
		}
	}

	public Result WriteExtraData(in JournalIntegritySaveDataFileSystem.ExtraData extraData)
	{
		return _fileSystem.WriteExtraData(in extraData).Ret();
	}

	public void ReadExtraData(out JournalIntegritySaveDataFileSystem.ExtraData outExtraData)
	{
		_fileSystem.ReadExtraData(out outExtraData);
	}

	public Result RollbackOnlyModified()
	{
		return BufferManagerUtility.DoContinuouslyUntilBufferIsAllocated(RollbackOnlyModifiedImpl, "RollbackOnlyModified").Ret();
		[CompilerGenerated]
		Result RollbackOnlyModifiedImpl()
		{
			using (new ScopedBufferManagerContextRegistration())
			{
				return _fileSystem.RollbackOnlyModified().Ret();
			}
		}
	}

	public static Result UpdateMac(in ValueSubStorage saveDataStorage, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		return JournalIntegritySaveDataFileSystem.UpdateMac(in saveDataStorage, macGenerator, hashGeneratorFactorySelector, minimumVersion).Ret();
	}

	public long GetCounterForBundledCommit()
	{
		return _fileSystem.GetCounterForBundledCommit();
	}

	public Result CommitFileSystem()
	{
		return Commit().Ret();
	}

	public void ExtractParameters(out JournalIntegritySaveDataParameters outParams)
	{
		outParams = default(JournalIntegritySaveDataParameters);
		_fileSystem.ExtractParameters(out outParams.BlockSize, out outParams.CountDataBlock, out outParams.CountJournalBlock, out outParams.CountExpandMax, out outParams.Version, out outParams.IsMetaSetVerificationEnabled);
	}

	public static JournalIntegritySaveDataParameters SetUpSaveDataParameters(long blockSize, long dataSize, long journalSize)
	{
		JournalIntegritySaveDataParameters result = default(JournalIntegritySaveDataParameters);
		result.CountDataBlock = (uint)((dataSize + blockSize - 1) / blockSize);
		result.CountJournalBlock = (uint)((journalSize + blockSize - 1) / blockSize);
		result.BlockSize = blockSize;
		result.CountExpandMax = 1;
		return result;
	}

	public Result AcceptVisitor(IInternalStorageFileSystemVisitor visitor)
	{
		return BufferManagerUtility.DoContinuouslyUntilBufferIsAllocated(AcceptVisitorImpl, "AcceptVisitor").Ret();
		Result AcceptVisitorImpl()
		{
			using (new ScopedBufferManagerContextRegistration())
			{
				BufferManagerUtility.EnableBlockingBufferManagerAllocation();
				return _fileSystem.AcceptVisitor(visitor).Ret();
			}
		}
	}

	public Result UpdateMac(IMacGenerator macGenerator)
	{
		return _fileSystem.UpdateMacAndCommit(macGenerator).Ret();
	}

	Result IInternalStorageFileSystem.WriteExtraData(in JournalIntegritySaveDataFileSystem.ExtraData extraData)
	{
		return WriteExtraData(in extraData);
	}
}
