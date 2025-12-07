using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Save;
using LibHac.FsSrv;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem.Save;

public class JournalIntegritySaveDataFileSystem : IFileSystem
{
	public struct ExtraData
	{
		public int Dummy;
	}

	public struct FileSystemLayoutHeader
	{
		public int Dummy;
	}

	[StructLayout(0, Size = 1)]
	public struct MasterHeader
	{
		public struct CommitData
		{
			public long Counter;
		}

		[StructLayout(0, Size = 1)]
		public struct CommitData2
		{
		}
	}

	public class ControlAreaHolder : global::System.IDisposable
	{
		private byte[] _header;

		private UniqueRef<MemoryStorage> _storage;

		private ulong _bufferSize;

		private ulong _bitmapSize;

		private int _version;

		private HashAlgorithmType _hashAlgorithmType;

		private bool _hashSaltEnabled;

		private bool _metaSetVerificationEnabled;

		public ControlAreaHolder()
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Dispose()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Reset(in MasterHeader header)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Clear()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Commit(ref MasterHeader header)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public HashAlgorithmType GetHashAlgorithmType()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public int GetVersion()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public bool IsHashSaltEnabled()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public bool IsMetaSetVerificationEnabled()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref MasterHeader.CommitData GetCommitData()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref MasterHeader.CommitData2 GetCommitData2()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref ExtraData GetExtraData()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetDuplexControlAreaStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetFileSystemRemapControlAreaStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetMetaRemapControlAreaStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetIntegrityControlAreaStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetJournalControlAreaStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetSaveDataControlAreaStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetLayeredHashIntegrityMetaControlAreaStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetSaveDataMetaAndJournalMetaRemapControlAreaStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetMasterHashStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetL1BitmapStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetIntegrityMetaMasterHashStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetFileSystemRemapMetaHashStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetMetaRemapMetaHashStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetSaveDataMetaAndJournalMetaRemapMetaHashStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	private ControlAreaHolder _controlArea;

	private ValueSubStorage _masterHeaderStorage;

	private BufferedStorage _bufferedFileSystemStorage;

	private BufferedStorage _bufferedMetaStorage;

	private RemapStorage _remappedFileSystemStorage;

	private RemapStorage _remappedMetaStorage;

	private HierarchicalDuplexStorage _duplexStorage;

	private JournalIntegritySaveDataStorage _journalIntegrityStorage;

	private HierarchicalIntegrityVerificationStorage _metaIntegrityStorage;

	private SaveDataFileSystemCore _saveFileSystemCore;

	private IBufferManager _bufferManager;

	private long _masterHeaderCacheHandle;

	private SdkRecursiveMutex _mutex;

	private bool _isInitialized;

	private bool _isFirstControlAreaMounted;

	private bool _isProvisionallyCommitted;

	private bool _isExtraDataModified;

	private IMacGenerator _macGenerator;

	private IHash256GeneratorFactorySelector _hashGeneratorFactorySelector;

	private uint _version;

	private ValueSubStorage _saveDataImageFileStorage;

	private UniqueRef<IStorage> _encryptedStorage;

	private UniqueRef<IStorage> _alignmentMatchingEncryptedStorage;

	private UniqueRef<BufferedStorage> _bufferedMetaSetStorage;

	private UniqueRef<RemapStorage> _remappedSaveDataMetaAndJournalMetaStorage;

	public JournalIntegritySaveDataFileSystem()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private SdkRecursiveMutex GetLocker()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void SetGenerateRandomFunction(FileSystemServer fsServer, RandomDataGenerator func)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CommitFileSystemCore(IMacGenerator macGenerator, long counterForBundledCommit)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FormatFileSystemLayoutHeader(out FileSystemLayoutHeader outFileSystemLayoutHeader, uint version, long remappedFileSystemTableSize, long remappedMetaTableSize, long remappedSaveDataMetaAndJournalMetaEntryTableSize, long blockSize, uint countAvailableBlock, uint countJournalBlock, bool isHashSaltEnabled, HashAlgorithmType hashAlgorithmType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void StoreMasterHeader()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result GetMasterHeader(ref MasterHeader masterHeader, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(in ValueSubStorage saveImageStorage, long sizeBlock, uint countDataBlock, uint countJournalBlock, int countExpandMax, FileSystemBufferManagerSet buffers, IBufferManager bufferManager, SdkRecursiveMutex locker, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, Optional<HashSalt> hashSalt, RandomDataGenerator encryptionKeyGenerator, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Expand(in ValueSubStorage saveImageStorage, uint countDataBlock, uint countJournalBlock, IBufferManager bufferManager, SdkRecursiveMutex locker, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result VerifyMasterHeader(in ValueSubStorage saveImageStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result ReadExtraData(out ExtraData outData, in ValueSubStorage saveImageStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void ExtractParameters(out long outBlockSize, out uint outCountDataBlock, out uint outCountJournalBlock, out int outCountExpandMax, out uint outVersion, out bool outIsMetaSetVerificationEnabled)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static Result ExpandMeta(out bool outNeedsCommit, in ValueSubStorage storageMetaRemapMeta, in ValueSubStorage storageRemappedFileSystem, in ValueSubStorage storageControlArea, in FileSystemLayoutHeader layoutHeaderOld, in FileSystemLayoutHeader layoutHeaderNew, long blockSize, IBufferManager bufferManager, IHash256GeneratorFactory hashGeneratorFactory, SdkRecursiveMutex mutex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result QuerySize(out long outSizeTotal, long sizeBlock, uint countAvailableBlock, uint countJournalBlock, int countExpandMax, uint minimumVersion)
	{
		outSizeTotal = 0L;
		return Result.Success;
	}

	private static Result Sign(global::System.Span<byte> outBuffer, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, global::System.ReadOnlySpan<byte> data)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static Result Verify(IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, global::System.ReadOnlySpan<byte> data, global::System.ReadOnlySpan<byte> signature)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static bool VerifyMasterHeaderContent(ref MasterHeader header, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static Result ReadMasterControlArea(out MasterHeader outHeader, out bool outIsProvisionallyCommitted, out bool outIsFirstControlAreaMounted, long headerBufferSize, in ValueSubStorage baseStorage, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static Result UpdateMasterControlAreaMac(in ValueSubStorage saveImageStorage, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result MountSaveData(in FileSystemLayoutHeader layoutHeader, in ValueSubStorage saveImageStorage, long blockSize, FileSystemBufferManagerSet integrityCacheBufferSet, IBufferManager bufferManager, SdkRecursiveMutex mutex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result MountIntegritySaveData(in FileSystemLayoutHeader layoutHeader, long blockSize, FileSystemBufferManagerSet integrityCacheBufferSet, IBufferManager bufferManager, SdkRecursiveMutex mutex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result RemountSaveData()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(in ValueSubStorage saveImageStorage, FileSystemBufferManagerSet integrityCacheBufferSet, IBufferManager duplicateCacheBuffer, SdkRecursiveMutex mutex, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result RollbackFileSystemCore(bool rollbackProvisionalCommits)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result UpdateMac(in ValueSubStorage saveImageStorage, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result RecoverMasterHeader(in ValueSubStorage saveImageStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsMetaSetVerificationEnabled(in FileSystemLayoutHeader header)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsMetaSetVerificationEnabled(uint version)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsHashSaltEnabled(in FileSystemLayoutHeader header)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsHashSaltEnabled(uint version)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result GetHashAlgorithmType(out HashAlgorithmType outType, in FileSystemLayoutHeader header)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static HashAlgorithmType GetHashAlgorithmType(uint version)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void SetVersionSupported(FileSystemServer fsServer, uint versionMin, uint versionMax)
	{
	}

	public Result WriteExtraData(in ExtraData extraData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ReadExtraData(out ExtraData outExtraData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static Result UpdateRemapMetaHashStorage(in ValueSubStorage remapMetaStorage, in ValueSubStorage remapMetaHashStorage, IHash256GeneratorFactory hashGeneratorFactory)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static Result VerifyRemapMetaHashStorage(in ValueSubStorage remapMetaStorage, in ValueSubStorage remapMetaHashStorage, IHash256GeneratorFactory hashGeneratorFactory)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoCommit()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoRollback()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetCounterForBundledCommit()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result UpdateMacAndCommit(IMacGenerator macGenerator)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result RollbackOnlyModified()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result AcceptVisitor(IInternalStorageFileSystemVisitor visitor)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
