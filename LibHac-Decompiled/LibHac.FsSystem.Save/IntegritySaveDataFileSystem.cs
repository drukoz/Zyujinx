using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Save;
using LibHac.FsSrv;
using LibHac.Os;

namespace LibHac.FsSystem.Save;

public class IntegritySaveDataFileSystem : IFileSystem
{
	[StructLayout(0, Size = 1)]
	public struct ExtraData
	{
	}

	[StructLayout(0, Size = 1)]
	public struct FileSystemLayoutHeader
	{
	}

	[StructLayout(0, Size = 1)]
	public struct MasterHeader
	{
	}

	public class ControlAreaHolder : global::System.IDisposable
	{
		private byte[] _header;

		private UniqueRef<MemoryStorage> _storage;

		private ulong _bufferSize;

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

		public ref ExtraData GetExtraData()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetIntegrityControlAreaStorage()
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

		public ref readonly ValueSubStorage GetMasterHashStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref readonly ValueSubStorage GetIntegrityMetaMasterHashStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	private ControlAreaHolder _controlArea;

	private ValueSubStorage _masterHeaderStorage;

	private BufferedStorage _bufferedFileSystemStorage;

	private BufferedStorage _bufferedMetaStorage;

	private ValueSubStorage _fileSystemStorage;

	private IntegritySaveDataStorage _integrityStorage;

	private HierarchicalIntegrityVerificationStorage _integrityMetaStorage;

	private SaveDataFileSystemCore _saveFileSystemCore;

	private IBufferManager _bufferManager;

	private long _masterHeaderCacheHandle;

	private SdkRecursiveMutex _mutex;

	private bool _isInitialized;

	private bool _isExtraDataModified;

	private bool _isFirstControlAreaMounted;

	private IMacGenerator _macGenerator;

	private IHash256GeneratorFactorySelector _hashGeneratorFactorySelector;

	private ValueSubStorage _saveDataImageFileStorage;

	private UniqueRef<IStorage> _encryptedStorage;

	private UniqueRef<IStorage> _alignmentMatchingEncryptedStorage;

	public static Result GetHashAlgorithmType(out HashAlgorithmType outType, in FileSystemLayoutHeader layoutHeader)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static HashAlgorithmType GetHashAlgorithmType(uint version)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public IntegritySaveDataFileSystem()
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

	public static void SetGenerateRandomFunction(FileSystemServer fsServer, RandomDataGenerator randomFunction)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void SetVersionSupported(FileSystemServer fsServer, uint versionMin, uint versionMax)
	{
	}

	private Result CommitFileSystemCore()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static Result FormatFileSystemLayoutHeader(out FileSystemLayoutHeader outFileSystemLayoutHeader, long blockSize, uint blockCount, HashAlgorithmType hashAlgorithmType, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result GetMasterHeader(ref MasterHeader masterHeader)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void StoreMasterHeader()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(in ValueSubStorage saveFileStorage, long blockSize, uint blockCount, FileSystemBufferManagerSet buffers, IBufferManager bufferManager, SdkRecursiveMutex mutex, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, RandomDataGenerator encryptionKeyGenerator, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result VerifyMasterHeader(in ValueSubStorage saveImageStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result ReadExtraData(out ExtraData outData, in ValueSubStorage saveImageStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result QuerySize(out long outSize, long blockSize, int blockCount, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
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

	private static Result ReadMasterControlArea(out MasterHeader outHeader, out bool outIsFirstControlAreaMounted, long headerBufferSize, in ValueSubStorage baseStorage, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result MountSaveData(in FileSystemLayoutHeader layoutHeader, in SubStorage saveImageStorage, long blockSize, FileSystemBufferManagerSet integrityCacheBufferSet, IBufferManager cacheBuffer, SdkRecursiveMutex mutex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result MountIntegritySaveData(in FileSystemLayoutHeader layoutHeader, FileSystemBufferManagerSet integrityCacheBufferSet, IBufferManager cacheBuffer, SdkRecursiveMutex mutex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(in SubStorage saveImageStorage, FileSystemBufferManagerSet integrityCacheBufferSet, IBufferManager cacheBuffer, SdkRecursiveMutex mutex, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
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

	protected override Result DoCommit()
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
}
