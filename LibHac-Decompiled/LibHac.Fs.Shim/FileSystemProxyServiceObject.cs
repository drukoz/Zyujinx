using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs.Shim;

public static class FileSystemProxyServiceObject
{
	public static SharedRef<IFileSystemProxy> GetFileSystemProxyServiceObject(this FileSystemClientImpl fs)
	{
		ref FileSystemProxyServiceObjectGlobals fileSystemProxyServiceObject = ref fs.Globals.FileSystemProxyServiceObject;
		using InitializationGuard initializationGuard = new InitializationGuard(ref fileSystemProxyServiceObject.FileSystemProxyServiceObjectInitGuard, fs.Globals.InitMutex);
		if (!initializationGuard.IsInitialized)
		{
			using SharedRef<IFileSystemProxy> sharedRef = GetFileSystemProxyServiceObjectImpl(fs);
			fileSystemProxyServiceObject.FileSystemProxyServiceObject.SetByMove(ref sharedRef.Ref);
		}
		return SharedRef<IFileSystemProxy>.CreateCopy(ref fileSystemProxyServiceObject.FileSystemProxyServiceObject);
	}

	private static SharedRef<IFileSystemProxy> GetFileSystemProxyServiceObjectImpl(FileSystemClientImpl fs)
	{
		ref SharedRef<IFileSystemProxy> dfcFileSystemProxyServiceObject = ref fs.Globals.FileSystemProxyServiceObject.DfcFileSystemProxyServiceObject;
		if (dfcFileSystemProxyServiceObject.HasValue)
		{
			return SharedRef<IFileSystemProxy>.CreateCopy(ref dfcFileSystemProxyServiceObject);
		}
		using SharedRef<IFileSystemProxy> sharedRef = default(SharedRef<IFileSystemProxy>);
		Result service = fs.Hos.Sm.GetService(ref sharedRef.Ref, string.op_Implicit("fsp-srv"));
		if (service.IsFailure())
		{
			throw new HorizonResultException(service, "Failed to get file system proxy service object.");
		}
		sharedRef.Get.SetCurrentProcess(fs.Hos.Os.GetCurrentProcessId().Value).IgnoreResult();
		return SharedRef<IFileSystemProxy>.CreateMove(ref sharedRef.Ref);
	}

	public static SharedRef<IFileSystemProxyForLoader> GetFileSystemProxyForLoaderServiceObject(this FileSystemClientImpl fs)
	{
		ref FileSystemProxyServiceObjectGlobals fileSystemProxyServiceObject = ref fs.Globals.FileSystemProxyServiceObject;
		using InitializationGuard initializationGuard = new InitializationGuard(ref fileSystemProxyServiceObject.FileSystemProxyForLoaderServiceObjectInitGuard, fs.Globals.InitMutex);
		if (!initializationGuard.IsInitialized)
		{
			using SharedRef<IFileSystemProxyForLoader> sharedRef = GetFileSystemProxyForLoaderServiceObjectImpl(fs);
			fileSystemProxyServiceObject.FileSystemProxyForLoaderServiceObject.SetByMove(ref sharedRef.Ref);
		}
		return SharedRef<IFileSystemProxyForLoader>.CreateCopy(ref fileSystemProxyServiceObject.FileSystemProxyForLoaderServiceObject);
	}

	private static SharedRef<IFileSystemProxyForLoader> GetFileSystemProxyForLoaderServiceObjectImpl(FileSystemClientImpl fs)
	{
		using SharedRef<IFileSystemProxyForLoader> sharedRef = default(SharedRef<IFileSystemProxyForLoader>);
		Result service = fs.Hos.Sm.GetService(ref sharedRef.Ref, string.op_Implicit("fsp-ldr"));
		if (service.IsFailure())
		{
			throw new HorizonResultException(service, "Failed to get file system proxy service object.");
		}
		sharedRef.Get.SetCurrentProcess(fs.Hos.Os.GetCurrentProcessId().Value).IgnoreResult();
		return SharedRef<IFileSystemProxyForLoader>.CreateMove(ref sharedRef.Ref);
	}

	public static SharedRef<IProgramRegistry> GetProgramRegistryServiceObject(this FileSystemClientImpl fs)
	{
		ref FileSystemProxyServiceObjectGlobals fileSystemProxyServiceObject = ref fs.Globals.FileSystemProxyServiceObject;
		using InitializationGuard initializationGuard = new InitializationGuard(ref fileSystemProxyServiceObject.ProgramRegistryServiceObjectInitGuard, fs.Globals.InitMutex);
		if (!initializationGuard.IsInitialized)
		{
			using SharedRef<IProgramRegistry> sharedRef = GetProgramRegistryServiceObjectImpl(fs);
			fileSystemProxyServiceObject.ProgramRegistryServiceObject.SetByMove(ref sharedRef.Ref);
		}
		return SharedRef<IProgramRegistry>.CreateCopy(ref fileSystemProxyServiceObject.ProgramRegistryServiceObject);
	}

	private static SharedRef<IProgramRegistry> GetProgramRegistryServiceObjectImpl(FileSystemClientImpl fs)
	{
		using SharedRef<IProgramRegistry> sharedRef = default(SharedRef<IProgramRegistry>);
		Result service = fs.Hos.Sm.GetService(ref sharedRef.Ref, string.op_Implicit("fsp-pr"));
		if (service.IsFailure())
		{
			throw new HorizonResultException(service, "Failed to get registry service object.");
		}
		sharedRef.Get.SetCurrentProcess(fs.Hos.Os.GetCurrentProcessId().Value).IgnoreResult();
		return SharedRef<IProgramRegistry>.CreateMove(ref sharedRef.Ref);
	}

	/// <summary>
	/// Sets an <see cref="T:LibHac.FsSrv.Sf.IFileSystemProxy" /> service object to use for direct function calls
	/// instead of going over IPC. If using a DFC service object, this function should be
	/// called before calling <see cref="M:LibHac.Fs.Shim.FileSystemProxyServiceObject.GetFileSystemProxyServiceObject(LibHac.Fs.FileSystemClientImpl)" />.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="serviceObject">The service object this <see cref="T:LibHac.Fs.FileSystemClient" /> will use.</param>
	public static void InitializeDfcFileSystemProxyServiceObject(this FileSystemClientImpl fs, [In][RequiresLocation] ref SharedRef<IFileSystemProxy> serviceObject)
	{
		fs.Globals.FileSystemProxyServiceObject.DfcFileSystemProxyServiceObject.SetByCopy(ref serviceObject);
	}
}
