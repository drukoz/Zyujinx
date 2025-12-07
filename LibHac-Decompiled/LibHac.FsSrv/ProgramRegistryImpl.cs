using System;
using LibHac.Fs;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Sf;

namespace LibHac.FsSrv;

/// <summary>
/// Used to add, remove or access the Program Registry.
/// </summary>
/// <remarks>Every process that is launched has information registered with FS. This information
/// is stored in a <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" /> and includes the process' process ID, program ID,
/// storage location and file system permissions. This allows FS to resolve the program ID and
/// verify the permissions of any process calling it. 
/// <para>Based on nnSdk 17.5.0 (FS 17.0.0)</para></remarks>
public class ProgramRegistryImpl : IProgramRegistry, global::System.IDisposable
{
	private ulong _processId;

	private FileSystemServer _fsServer;

	private ref ProgramRegistryImplGlobals Globals => ref _fsServer.Globals.ProgramRegistryImpl;

	public ProgramRegistryImpl(FileSystemServer server)
	{
		_fsServer = server;
		_processId = 18446744073709551615uL;
	}

	public void Dispose()
	{
	}

	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidArgument" />: The process ID is already registered.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" />: Insufficient permissions.</returns>
	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramRegistryManager.RegisterProgram(System.UInt64,LibHac.Ncm.ProgramId,LibHac.Ncm.StorageId,System.ReadOnlySpan{System.Byte},System.ReadOnlySpan{System.Byte})" />
	public Result RegisterProgram(ulong processId, ProgramId programId, StorageId storageId, InBuffer accessControlData, long accessControlDataSize, InBuffer accessControlDescriptor, long accessControlDescriptorSize)
	{
		if (!_fsServer.IsInitialProgram(_processId))
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (accessControlDataSize > accessControlData.Size)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (accessControlDescriptorSize > accessControlDescriptor.Size)
		{
			return ResultFs.InvalidSize.Log();
		}
		return Globals.ServiceImpl.RegisterProgramInfo(processId, programId, storageId, accessControlData.Buffer.Slice(0, (int)accessControlDataSize), accessControlDescriptor.Buffer.Slice(0, (int)accessControlDescriptorSize)).Ret();
	}

	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidArgument" />: The process ID is not registered.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" />: Insufficient permissions.</returns>
	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramRegistryManager.UnregisterProgram(System.UInt64)" />
	public Result UnregisterProgram(ulong processId)
	{
		if (!_fsServer.IsInitialProgram(_processId))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return Globals.ServiceImpl.UnregisterProgramInfo(processId).Ret();
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramRegistryManager.GetProgramInfo(LibHac.FsSrv.Impl.ProgramInfo@,System.UInt64)" />
	public Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		return Globals.ServiceImpl.GetProgramInfo(out programInfo, processId).Ret();
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramRegistryManager.GetProgramInfoByProgramId(LibHac.FsSrv.Impl.ProgramInfo@,System.UInt64)" />
	public Result GetProgramInfoByProgramId(out ProgramInfo programInfo, ulong programId)
	{
		return Globals.ServiceImpl.GetProgramInfoByProgramId(out programInfo, programId).Ret();
	}

	/// <summary>
	/// Sets the process ID of the process that will use this service via IPC.
	/// </summary>
	/// <param name="processId">The process ID to set.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result SetCurrentProcess(ulong processId)
	{
		_processId = processId;
		return Result.Success;
	}

	/// <summary>
	/// Sets the <see cref="T:LibHac.FsSrv.ProgramRegistryServiceImpl" /> used by the provided <see cref="T:LibHac.FsSrv.FileSystemServer" />.
	/// This function must be called before calling functions on a <see cref="T:LibHac.FsSrv.ProgramRegistryImpl" />.
	/// This function must not be called more than once.
	/// </summary>
	/// <param name="fsServer">The <see cref="T:LibHac.FsSrv.FileSystemServer" /> to initialize.</param>
	/// <param name="serviceImpl">The <see cref="T:LibHac.FsSrv.ProgramRegistryServiceImpl" />
	/// that <paramref name="fsServer" /> will use.</param>
	public static void Initialize(FileSystemServer fsServer, ProgramRegistryServiceImpl serviceImpl)
	{
		fsServer.Globals.ProgramRegistryImpl.ServiceImpl = serviceImpl;
	}
}
