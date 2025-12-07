namespace LibHac.FsSrv;

public static class FileSystemProxyImplGlobalMethods
{
	public static void InitializeFileSystemProxy(this FileSystemServer fsSrv, FileSystemProxyConfiguration configuration)
	{
		ref FileSystemProxyImplGlobals fileSystemProxyImpl = ref fsSrv.Globals.FileSystemProxyImpl;
		fileSystemProxyImpl.FileSystemProxyCoreImpl.Set(new FileSystemProxyCoreImpl(configuration.FsCreatorInterfaces, configuration.BaseFileSystemService));
		fileSystemProxyImpl.BaseStorageServiceImpl = configuration.BaseStorageService;
		fileSystemProxyImpl.BaseFileSystemServiceImpl = configuration.BaseFileSystemService;
		fileSystemProxyImpl.NcaFileSystemServiceImpl = configuration.NcaFileSystemService;
		fileSystemProxyImpl.SaveDataFileSystemServiceImpl = configuration.SaveDataFileSystemService;
		fileSystemProxyImpl.AccessFailureManagementServiceImpl = configuration.AccessFailureManagementService;
		fileSystemProxyImpl.TimeServiceImpl = configuration.TimeService;
		fileSystemProxyImpl.StatusReportServiceImpl = configuration.StatusReportService;
		fileSystemProxyImpl.ProgramRegistryServiceImpl = configuration.ProgramRegistryService;
		fileSystemProxyImpl.AccessLogServiceImpl = configuration.AccessLogService;
		fileSystemProxyImpl.DebugConfigurationServiceImpl = configuration.DebugConfigurationService;
	}
}
