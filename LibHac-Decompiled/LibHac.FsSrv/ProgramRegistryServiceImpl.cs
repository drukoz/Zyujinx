using System;
using LibHac.Fs;
using LibHac.FsSrv.Impl;
using LibHac.Ncm;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Manages the main program registry and the multi-program registry.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class ProgramRegistryServiceImpl : global::System.IDisposable
{
	public struct Configuration
	{
		public FileSystemServer FsServer;
	}

	private Configuration _config;

	private ProgramRegistryManager _registryManager;

	private ProgramIndexMapInfoManager _programIndexManager;

	public ProgramRegistryServiceImpl(in Configuration config)
	{
		_config = config;
		_registryManager = new ProgramRegistryManager(_config.FsServer);
		_programIndexManager = new ProgramIndexMapInfoManager();
	}

	public void Dispose()
	{
		_registryManager?.Dispose();
		_programIndexManager?.Dispose();
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramRegistryManager.RegisterProgram(System.UInt64,LibHac.Ncm.ProgramId,LibHac.Ncm.StorageId,System.ReadOnlySpan{System.Byte},System.ReadOnlySpan{System.Byte})" />
	public Result RegisterProgramInfo(ulong processId, ProgramId programId, StorageId storageId, global::System.ReadOnlySpan<byte> accessControlData, global::System.ReadOnlySpan<byte> accessControlDescriptor)
	{
		return _registryManager.RegisterProgram(processId, programId, storageId, accessControlData, accessControlDescriptor).Ret();
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramRegistryManager.UnregisterProgram(System.UInt64)" />
	public Result UnregisterProgramInfo(ulong processId)
	{
		return _registryManager.UnregisterProgram(processId).Ret();
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramRegistryManager.GetProgramInfo(LibHac.FsSrv.Impl.ProgramInfo@,System.UInt64)" />
	public Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		return _registryManager.GetProgramInfo(out programInfo, processId).Ret();
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramRegistryManager.GetProgramInfoByProgramId(LibHac.FsSrv.Impl.ProgramInfo@,System.UInt64)" />
	public Result GetProgramInfoByProgramId(out ProgramInfo programInfo, ulong programId)
	{
		return _registryManager.GetProgramInfoByProgramId(out programInfo, programId).Ret();
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramIndexMapInfoManager.Reset(System.ReadOnlySpan{LibHac.Fs.ProgramIndexMapInfo})" />
	public Result ResetProgramIndexMapInfo(global::System.ReadOnlySpan<ProgramIndexMapInfo> programIndexMapInfo)
	{
		return _programIndexManager.Reset(programIndexMapInfo).Ret();
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramIndexMapInfoManager.Get(LibHac.Ncm.ProgramId)" />
	public Optional<ProgramIndexMapInfo> GetProgramIndexMapInfo(ProgramId programId)
	{
		return _programIndexManager.Get(programId);
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.Impl.ProgramIndexMapInfoManager.GetProgramId(LibHac.Ncm.ProgramId,System.Byte)" />
	public ProgramId GetProgramIdByIndex(ProgramId programId, byte programIndex)
	{
		return _programIndexManager.GetProgramId(programId, programIndex);
	}

	/// <summary>
	/// Gets the number of programs in the currently registered application.
	/// </summary>
	/// <returns>The number of programs.</returns>
	public int GetProgramIndexMapInfoCount()
	{
		return _programIndexManager.GetProgramCount();
	}

	public ProgramId GetApplicationProgramProgramIdByPatchProgramProgramId(ProgramId programId)
	{
		return _programIndexManager.GetApplicationProgramId(programId);
	}

	public ProgramId GetApplicationHtmlDocumentProgramIdByPatchProgramProgramId(ProgramId programId)
	{
		return GetApplicationProgramProgramIdByPatchProgramProgramId(programId);
	}
}
