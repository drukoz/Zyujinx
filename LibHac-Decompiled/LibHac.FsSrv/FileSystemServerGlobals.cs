using System;
using LibHac.Common;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Storage;
using LibHac.FsSystem;

namespace LibHac.FsSrv;

[NonCopyableDisposable]
internal struct FileSystemServerGlobals : global::System.IDisposable
{
	public HorizonClient Hos;

	public object InitMutex;

	public FileSystemProxyImplGlobals FileSystemProxyImpl;

	public ProgramRegistryImplGlobals ProgramRegistryImpl;

	public DeviceEventSimulatorGlobals DeviceEventSimulator;

	public AccessControlGlobals AccessControl;

	public ProgramInfoGlobals ProgramInfo;

	public StorageDeviceManagerFactoryGlobals StorageDeviceManagerFactory;

	public SaveDataSharedFileStorageGlobals SaveDataSharedFileStorage;

	public MultiCommitManagerGlobals MultiCommitManager;

	public LocationResolverSetGlobals LocationResolverSet;

	public PooledBufferGlobals PooledBuffer;

	public GameCardServiceGlobals GameCardService;

	public HierarchicalIntegrityVerificationStorageGlobals HierarchicalIntegrityVerificationStorage;

	public SpeedEmulationConfigurationGlobals SpeedEmulationConfiguration;

	public void Initialize(HorizonClient horizonClient, FileSystemServer fsServer)
	{
		Hos = horizonClient;
		InitMutex = new object();
		SaveDataSharedFileStorage.Initialize(fsServer);
		MultiCommitManager.Initialize();
		LocationResolverSet.Initialize();
		PooledBuffer.Initialize();
		GameCardService.Initialize();
		HierarchicalIntegrityVerificationStorage.Initialize(fsServer);
	}

	public void Dispose()
	{
		GameCardService.Dispose();
	}
}
