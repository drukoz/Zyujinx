using System;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Fs.Shim;
using LibHac.FsSystem;

namespace LibHac.Fs;

[NonCopyable]
internal struct FileSystemClientGlobals : global::System.IDisposable
{
	public HorizonClient Hos;

	public object InitMutex;

	public AccessLogGlobals AccessLog;

	public UserMountTableGlobals UserMountTable;

	public FileSystemProxyServiceObjectGlobals FileSystemProxyServiceObject;

	public FsContextHandlerGlobals FsContextHandler;

	public ResultHandlingUtilityGlobals ResultHandlingUtility;

	public DirectorySaveDataFileSystemGlobals DirectorySaveDataFileSystem;

	public FileDataCacheShim.Globals FileDataCache;

	public void Initialize(FileSystemClient fsClient, HorizonClient horizonClient)
	{
		Hos = horizonClient;
		InitMutex = new object();
		AccessLog.Initialize(fsClient);
		UserMountTable.Initialize(fsClient);
		FsContextHandler.Initialize(fsClient);
		DirectorySaveDataFileSystem.Initialize(fsClient);
	}

	public void Dispose()
	{
		FileSystemProxyServiceObject.Dispose();
	}
}
