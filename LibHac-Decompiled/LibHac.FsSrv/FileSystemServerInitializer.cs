using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Impl;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage;
using LibHac.FsSystem;
using LibHac.Sm;

namespace LibHac.FsSrv;

public static class FileSystemServerInitializer
{
	private class FileSystemProxyService : IServiceObject, global::System.IDisposable
	{
		private readonly FileSystemServer _server;

		public FileSystemProxyService(FileSystemServer server)
		{
			_server = server;
		}

		public Result GetServiceObject(ref SharedRef<global::System.IDisposable> outServiceObject)
		{
			using SharedRef<IFileSystemProxy> sharedRef = _server.Impl.GetFileSystemProxyServiceObject();
			outServiceObject.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}

		public void Dispose()
		{
		}
	}

	private class FileSystemProxyForLoaderService : IServiceObject, global::System.IDisposable
	{
		private readonly FileSystemServer _server;

		public FileSystemProxyForLoaderService(FileSystemServer server)
		{
			_server = server;
		}

		public Result GetServiceObject(ref SharedRef<global::System.IDisposable> outServiceObject)
		{
			using SharedRef<IFileSystemProxyForLoader> sharedRef = _server.Impl.GetFileSystemProxyForLoaderServiceObject();
			outServiceObject.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}

		public void Dispose()
		{
		}
	}

	private class ProgramRegistryService : IServiceObject, global::System.IDisposable
	{
		private readonly FileSystemServer _server;

		public ProgramRegistryService(FileSystemServer server)
		{
			_server = server;
		}

		public Result GetServiceObject(ref SharedRef<global::System.IDisposable> outServiceObject)
		{
			using SharedRef<IProgramRegistry> sharedRef = _server.Impl.GetProgramRegistryServiceObject();
			outServiceObject.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}

		public void Dispose()
		{
		}
	}

	private class DummyStackUsageReporter : IStackUsageReporter
	{
		public uint GetStackUsage()
		{
			return 0u;
		}
	}

	private const ulong SpeedEmulationProgramIdWithoutPlatformIdMinimum = 0uL;

	private const ulong SpeedEmulationProgramIdWithoutPlatformIdMaximum = 8191uL;

	private const uint ContentDivisionSize = 4294901760u;

	private const int BufferManagerHeapSize = 14680064;

	private const int BufferManagerCacheSize = 1024;

	private const int BufferManagerBlockSize = 16384;

	/// <summary>
	/// Initializes a <see cref="T:LibHac.FsSrv.FileSystemServer" /> with the provided <see cref="T:LibHac.FsSrv.FileSystemServerConfig" />.
	/// </summary>
	/// <param name="client">The <see cref="T:LibHac.HorizonClient" /> that <paramref name="server" /> was created with.</param>
	/// <param name="server">The <see cref="T:LibHac.FsSrv.FileSystemServer" /> to initialize.</param>
	/// <param name="config">The config for initializing <paramref name="server" />.</param>
	public static void InitializeWithConfig(HorizonClient client, FileSystemServer server, FileSystemServerConfig config)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		if (config.FsCreators == null)
		{
			throw new ArgumentException("FsCreators must not be null");
		}
		if (config.StorageDeviceManagerFactory == null)
		{
			throw new ArgumentException("StorageDeviceManagerFactory must not be null");
		}
		server.SetDebugFlagEnabled(isEnabled: false);
		server.Storage.InitializeStorageDeviceManagerFactory(config.StorageDeviceManagerFactory);
		FileSystemProxyConfiguration fileSystemProxyConfiguration = InitializeFileSystemProxy(server, config);
		SharedRef<IFileSystemProxy> serviceObject = server.Impl.GetFileSystemProxyServiceObject();
		try
		{
			ulong value = client.Os.GetCurrentProcessId().Value;
			serviceObject.Get.SetCurrentProcess(value).IgnoreResult();
			client.Fs.Impl.InitializeDfcFileSystemProxyServiceObject(ref serviceObject);
			InitializeFileSystemProxyServer(client, server);
			using SharedRef<SaveDataFileSystemService> sharedRef = SaveDataFileSystemService.CreateShared(fileSystemProxyConfiguration.SaveDataFileSystemService, value);
			sharedRef.Get.CleanUpTemporaryStorage().IgnoreResult();
			sharedRef.Get.CleanUpSaveData().IgnoreResult();
			sharedRef.Get.CompleteSaveDataExtension().IgnoreResult();
			sharedRef.Get.FixSaveData().IgnoreResult();
			sharedRef.Get.RecoverMultiCommit().IgnoreResult();
			config.StorageDeviceManagerFactory.SetReady(StorageDevicePortId.SdCard, null);
			config.StorageDeviceManagerFactory.SetReady(StorageDevicePortId.GameCard, null);
			if (client.Fs.IsSdCardInserted())
			{
				client.Fs.SetSdCardAccessibility(isAccessible: true);
			}
		}
		finally
		{
			((global::System.IDisposable)serviceObject).Dispose();
		}
	}

	private static FileSystemProxyConfiguration InitializeFileSystemProxy(FileSystemServer server, FileSystemServerConfig config)
	{
		FileSystemBufferManager fileSystemBufferManager = new FileSystemBufferManager();
		global::System.Memory<byte> heapBuffer = global::System.Memory<byte>.op_Implicit(GC.AllocateArray<byte>(14680064, true));
		fileSystemBufferManager.Initialize(1024, heapBuffer, 16384);
		DebugConfigurationServiceImpl.Configuration config2 = default(DebugConfigurationServiceImpl.Configuration);
		config2.IsDisabled = false;
		DebugConfigurationServiceImpl debugConfigurationServiceImpl = new DebugConfigurationServiceImpl(in config2);
		SaveDataIndexerManager saveIndexerManager = new SaveDataIndexerManager(server.Hos.Fs, LibHac.Fs.SaveData.SaveIndexerId, new ArrayPoolMemoryResource(), new SdHandleManager(server), isBisUserRedirectionEnabled: false);
		ProgramRegistryServiceImpl.Configuration config3 = default(ProgramRegistryServiceImpl.Configuration);
		config3.FsServer = server;
		ProgramRegistryServiceImpl programRegistryServiceImpl = new ProgramRegistryServiceImpl(in config3);
		ProgramRegistryImpl.Initialize(server, programRegistryServiceImpl);
		BaseStorageServiceImpl.Configuration configuration = default(BaseStorageServiceImpl.Configuration);
		configuration.BisStorageCreator = config.FsCreators.BuiltInStorageCreator;
		configuration.GameCardStorageCreator = config.FsCreators.GameCardStorageCreator;
		configuration.FsServer = server;
		BaseStorageServiceImpl baseStorageService = new BaseStorageServiceImpl(in configuration);
		TimeServiceImpl timeService = new TimeServiceImpl(server);
		BaseFileSystemServiceImpl.Configuration configuration2 = default(BaseFileSystemServiceImpl.Configuration);
		configuration2.BisFileSystemCreator = config.FsCreators.BuiltInStorageFileSystemCreator;
		configuration2.GameCardFileSystemCreator = config.FsCreators.GameCardFileSystemCreator;
		configuration2.SdCardFileSystemCreator = config.FsCreators.SdCardFileSystemCreator;
		configuration2.BisWiperCreator = BisWiper.CreateWiper;
		configuration2.FsServer = server;
		BaseFileSystemServiceImpl baseFileSystemServiceImpl = new BaseFileSystemServiceImpl(in configuration2);
		AccessFailureManagementServiceImpl.Configuration configuration3 = default(AccessFailureManagementServiceImpl.Configuration);
		configuration3.FsServer = server;
		AccessFailureManagementServiceImpl accessFailureManagementService = new AccessFailureManagementServiceImpl(in configuration3);
		InternalProgramIdRangeForSpeedEmulation speedEmulationRange = new InternalProgramIdRangeForSpeedEmulation(0uL, 8191uL);
		NcaFileSystemServiceImpl.Configuration configuration4 = default(NcaFileSystemServiceImpl.Configuration);
		configuration4.BaseFsService = baseFileSystemServiceImpl;
		configuration4.LocalFsCreator = config.FsCreators.LocalFileSystemCreator;
		configuration4.TargetManagerFsCreator = config.FsCreators.TargetManagerFileSystemCreator;
		configuration4.PartitionFsCreator = config.FsCreators.PartitionFileSystemCreator;
		configuration4.RomFsCreator = config.FsCreators.RomFileSystemCreator;
		configuration4.StorageOnNcaCreator = config.FsCreators.StorageOnNcaCreator;
		configuration4.SubDirectoryFsCreator = config.FsCreators.SubDirectoryFileSystemCreator;
		configuration4.EncryptedFsCreator = config.FsCreators.EncryptedFileSystemCreator;
		configuration4.ProgramRegistryService = programRegistryServiceImpl;
		configuration4.AccessFailureManagementService = accessFailureManagementService;
		configuration4.SpeedEmulationRange = speedEmulationRange;
		configuration4.AddOnContentDivisionSize = 4294901760L;
		configuration4.RomDivisionSize = 4294901760L;
		configuration4.FsServer = server;
		NcaFileSystemServiceImpl ncaFileSystemServiceImpl = new NcaFileSystemServiceImpl(in configuration4);
		SaveDataFileSystemServiceImpl.Configuration configuration5 = default(SaveDataFileSystemServiceImpl.Configuration);
		configuration5.BaseFsService = baseFileSystemServiceImpl;
		configuration5.TimeService = timeService;
		configuration5.LocalFsCreator = config.FsCreators.LocalFileSystemCreator;
		configuration5.TargetManagerFsCreator = config.FsCreators.TargetManagerFileSystemCreator;
		configuration5.SaveFsCreator = config.FsCreators.SaveDataFileSystemCreator;
		configuration5.EncryptedFsCreator = config.FsCreators.EncryptedFileSystemCreator;
		configuration5.ProgramRegistryService = programRegistryServiceImpl;
		configuration5.BufferManager = fileSystemBufferManager;
		configuration5.GenerateRandomData = config.RandomGenerator;
		configuration5.IsPseudoSaveData = () => true;
		configuration5.SaveDataFileSystemCacheCount = 1;
		configuration5.SaveIndexerManager = saveIndexerManager;
		configuration5.DebugConfigService = debugConfigurationServiceImpl;
		configuration5.JournalIntegritySaveDataVersion = 327680u;
		configuration5.JournalIntegritySupportedVersionMin = 262144u;
		configuration5.JournalIntegritySupportedVersionMax = 327680u;
		configuration5.IntegritySaveDataVersion = 65536u;
		configuration5.IntegritySupportedVersionMin = 65536u;
		configuration5.IntegritySupportedVersionMax = 65536u;
		configuration5.FsServer = server;
		SaveDataFileSystemServiceImpl saveDataFileSystemServiceImpl = new SaveDataFileSystemServiceImpl(in configuration5);
		StatusReportServiceImpl.Configuration configuration6 = default(StatusReportServiceImpl.Configuration);
		configuration6.NcaFileSystemServiceImpl = ncaFileSystemServiceImpl;
		configuration6.SaveDataFileSystemServiceImpl = saveDataFileSystemServiceImpl;
		configuration6.BufferManagerMemoryReport = null;
		configuration6.ExpHeapMemoryReport = null;
		configuration6.BufferPoolMemoryReport = null;
		configuration6.GetPatrolAllocateCounts = null;
		configuration6.MainThreadStackUsageReporter = new DummyStackUsageReporter();
		configuration6.IpcWorkerThreadStackUsageReporter = new DummyStackUsageReporter();
		configuration6.PipeLineWorkerThreadStackUsageReporter = new DummyStackUsageReporter();
		configuration6.FsServer = server;
		StatusReportServiceImpl statusReportService = new StatusReportServiceImpl(in configuration6);
		AccessLogServiceImpl.Configuration configuration7 = default(AccessLogServiceImpl.Configuration);
		configuration7.MinimumProgramIdForSdCardLog = 72057594037940224uL;
		configuration7.FsServer = server;
		AccessLogServiceImpl accessLogService = new AccessLogServiceImpl(in configuration7);
		FileSystemProxyConfiguration fileSystemProxyConfiguration = new FileSystemProxyConfiguration
		{
			FsCreatorInterfaces = config.FsCreators,
			BaseStorageService = baseStorageService,
			BaseFileSystemService = baseFileSystemServiceImpl,
			NcaFileSystemService = ncaFileSystemServiceImpl,
			SaveDataFileSystemService = saveDataFileSystemServiceImpl,
			AccessFailureManagementService = accessFailureManagementService,
			TimeService = timeService,
			StatusReportService = statusReportService,
			ProgramRegistryService = programRegistryServiceImpl,
			AccessLogService = accessLogService,
			DebugConfigurationService = debugConfigurationServiceImpl
		};
		server.InitializeFileSystemProxy(fileSystemProxyConfiguration);
		return fileSystemProxyConfiguration;
	}

	private static void InitializeFileSystemProxyServer(HorizonClient client, FileSystemServer server)
	{
		client.Sm.RegisterService(new FileSystemProxyService(server), string.op_Implicit("fsp-srv")).IgnoreResult();
		client.Sm.RegisterService(new FileSystemProxyForLoaderService(server), string.op_Implicit("fsp-ldr")).IgnoreResult();
		client.Sm.RegisterService(new ProgramRegistryService(server), string.op_Implicit("fsp-pr")).IgnoreResult();
	}
}
