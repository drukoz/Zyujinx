using LibHac.Util;

namespace LibHac.FsSrv;

internal struct FileSystemProxyImplGlobals
{
	public NcaFileSystemServiceImpl NcaFileSystemServiceImpl;

	public SaveDataFileSystemServiceImpl SaveDataFileSystemServiceImpl;

	public BaseStorageServiceImpl BaseStorageServiceImpl;

	public BaseFileSystemServiceImpl BaseFileSystemServiceImpl;

	public AccessFailureManagementServiceImpl AccessFailureManagementServiceImpl;

	public TimeServiceImpl TimeServiceImpl;

	public StatusReportServiceImpl StatusReportServiceImpl;

	public ProgramRegistryServiceImpl ProgramRegistryServiceImpl;

	public AccessLogServiceImpl AccessLogServiceImpl;

	public DebugConfigurationServiceImpl DebugConfigurationServiceImpl;

	public Optional<FileSystemProxyCoreImpl> FileSystemProxyCoreImpl;
}
