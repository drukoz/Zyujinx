using System;
using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs.Shim;

[NonCopyable]
internal struct FileSystemProxyServiceObjectGlobals : global::System.IDisposable
{
	public global::System.IntPtr FileSystemProxyServiceObjectInitGuard;

	public SharedRef<IFileSystemProxy> FileSystemProxyServiceObject;

	public global::System.IntPtr FileSystemProxyForLoaderServiceObjectInitGuard;

	public SharedRef<IFileSystemProxyForLoader> FileSystemProxyForLoaderServiceObject;

	public global::System.IntPtr ProgramRegistryServiceObjectInitGuard;

	public SharedRef<IProgramRegistry> ProgramRegistryServiceObject;

	public SharedRef<IFileSystemProxy> DfcFileSystemProxyServiceObject;

	public void Dispose()
	{
		FileSystemProxyServiceObject.Destroy();
		FileSystemProxyServiceObjectInitGuard = (global::System.IntPtr)0;
		FileSystemProxyForLoaderServiceObject.Destroy();
		FileSystemProxyForLoaderServiceObjectInitGuard = (global::System.IntPtr)0;
		ProgramRegistryServiceObject.Destroy();
		ProgramRegistryServiceObjectInitGuard = (global::System.IntPtr)0;
		DfcFileSystemProxyServiceObject.Destroy();
	}
}
