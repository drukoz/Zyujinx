using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.Keys;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.FsCreator;
using LibHac.FsSrv.Storage;
using LibHac.FsSystem;
using LibHac.Gc;
using LibHac.Sdmmc;

namespace LibHac.FsSrv;

public class DefaultFsServerObjects
{
	[field: CompilerGenerated]
	public FileSystemCreatorInterfaces FsCreators
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public EmulatedGameCard GameCard
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public SdmmcApi Sdmmc
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public GameCardEmulated GameCardNew
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public EmulatedStorageDeviceManagerFactory StorageDeviceManagerFactory
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public static DefaultFsServerObjects GetDefaultEmulatedCreators(IFileSystem rootFileSystem, KeySet keySet, FileSystemServer fsServer, RandomDataGenerator randomGenerator)
	{
		FileSystemCreatorInterfaces fileSystemCreatorInterfaces = new FileSystemCreatorInterfaces();
		EmulatedGameCard gameCard = new EmulatedGameCard(keySet);
		GameCardEmulated gameCardEmulated = new GameCardEmulated();
		SdmmcApi sdmmc = new SdmmcApi(fsServer);
		GameCardStorageCreator gameCardStorageCreator = new GameCardStorageCreator(fsServer);
		SharedRef<IFileSystem> rootFileSystem2 = new SharedRef<IFileSystem>(rootFileSystem);
		try
		{
			ArrayPoolMemoryResource arrayPoolMemoryResource = new ArrayPoolMemoryResource();
			IBufferManager bufferManager = null;
			IHash256GeneratorFactorySelector hashGeneratorFactorySelector = null;
			fileSystemCreatorInterfaces.RomFileSystemCreator = new RomFileSystemCreator();
			fileSystemCreatorInterfaces.PartitionFileSystemCreator = new PartitionFileSystemCreator();
			NcaReaderInitializer ncaReaderInitializer = InitializeNcaReader;
			NcaCompressionConfiguration compressionConfig = default(NcaCompressionConfiguration);
			fileSystemCreatorInterfaces.StorageOnNcaCreator = new StorageOnNcaCreator(arrayPoolMemoryResource, bufferManager, ncaReaderInitializer, in compressionConfig, hashGeneratorFactorySelector);
			fileSystemCreatorInterfaces.TargetManagerFileSystemCreator = new TargetManagerFileSystemCreator();
			fileSystemCreatorInterfaces.SubDirectoryFileSystemCreator = new SubDirectoryFileSystemCreator();
			fileSystemCreatorInterfaces.SaveDataFileSystemCreator = new SaveDataFileSystemCreator(fsServer, null, randomGenerator);
			fileSystemCreatorInterfaces.GameCardStorageCreator = gameCardStorageCreator;
			fileSystemCreatorInterfaces.GameCardFileSystemCreator = new GameCardFileSystemCreator(arrayPoolMemoryResource, gameCardStorageCreator, fsServer);
			fileSystemCreatorInterfaces.EncryptedFileSystemCreator = new EncryptedFileSystemCreator(keySet);
			fileSystemCreatorInterfaces.BuiltInStorageFileSystemCreator = new EmulatedBisFileSystemCreator(ref rootFileSystem2);
			fileSystemCreatorInterfaces.SdCardFileSystemCreator = new EmulatedSdCardFileSystemCreator(sdmmc, ref rootFileSystem2);
			EmulatedStorageDeviceManagerFactory storageDeviceManagerFactory = new EmulatedStorageDeviceManagerFactory(fsServer, sdmmc, gameCardEmulated, hasGameCard: true);
			return new DefaultFsServerObjects
			{
				FsCreators = fileSystemCreatorInterfaces,
				GameCard = gameCard,
				Sdmmc = sdmmc,
				GameCardNew = gameCardEmulated,
				StorageDeviceManagerFactory = storageDeviceManagerFactory
			};
		}
		finally
		{
			((global::System.IDisposable)rootFileSystem2).Dispose();
		}
	}

	public static Result InitializeNcaReader(ref SharedRef<NcaReader> outReader, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, in NcaCompressionConfiguration compressionConfig, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, ContentAttributes contentAttributes)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
