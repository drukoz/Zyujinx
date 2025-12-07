using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Impl;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Used to perform operations on the program index registry.
/// </summary>
/// <remarks>Appropriate methods calls on IFileSystemProxy are forwarded to this class
/// which then checks the calling process' permissions and performs the requested operation.
/// <para>Based on nnSdk 17.5.0 (FS 17.0.0)</para></remarks>
internal readonly struct ProgramIndexRegistryService
{
	private readonly ProgramRegistryServiceImpl _serviceImpl;

	private readonly ulong _processId;

	private readonly FileSystemServer _fsServer;

	public ProgramIndexRegistryService(FileSystemServer fsServer, ProgramRegistryServiceImpl serviceImpl, ulong processId)
	{
		_serviceImpl = serviceImpl;
		_processId = processId;
		_fsServer = fsServer;
	}

	/// <summary>
	/// Unregisters any previously registered program index map info and registers the provided map info.
	/// </summary>
	/// <param name="programIndexMapInfo">A buffer containing the program map info to register.</param>
	/// <param name="programCount">The number of programs to register. The provided buffer must be
	/// large enough to hold this many <see cref="T:LibHac.Fs.ProgramIndexMapInfo" /> entries.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" />: Insufficient permissions.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidSize" />: The buffer was too small to hold the specified
	/// number of <see cref="T:LibHac.Fs.ProgramIndexMapInfo" /> entries.</returns>
	public Result RegisterProgramIndexMapInfo(InBuffer programIndexMapInfo, int programCount)
	{
		using (ProgramRegistryImpl programRegistryImpl = new ProgramRegistryImpl(_fsServer))
		{
			ProgramInfo programInfo;
			Result programInfo2 = programRegistryImpl.GetProgramInfo(out programInfo, _processId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!programInfo.AccessControl.CanCall(OperationType.RegisterProgramIndexMapInfo))
			{
				return ResultFs.PermissionDenied.Log();
			}
		}
		if (programCount == 0)
		{
			return Result.Success;
		}
		if (programIndexMapInfo.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		global::System.ReadOnlySpan<ProgramIndexMapInfo> readOnlySpan = programIndexMapInfo.AsSpan<ProgramIndexMapInfo>();
		if (readOnlySpan.Length < programCount)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _serviceImpl.ResetProgramIndexMapInfo(readOnlySpan.Slice(0, programCount)).Ret();
	}

	/// <summary>
	/// Gets the multi-program index of the calling process and the number of programs
	/// in the current application.
	/// </summary>
	/// <param name="programIndex">When this method returns successfully, contains the
	/// program index of the calling process.</param>
	/// <param name="programCount">When this method returns successfully, contains the
	/// number of programs in the current application.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.ProgramInfoNotFound" />: The calling program was not found
	/// in the program registry. Something's wrong with Loader if this happens.</returns>
	public Result GetProgramIndex(out int programIndex, out int programCount)
	{
		UnsafeHelpers.SkipParamInit<int, int>(out programIndex, out programCount);
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo, _processId);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		Optional<ProgramIndexMapInfo> programIndexMapInfo = _serviceImpl.GetProgramIndexMapInfo(programInfo.ProgramId);
		programIndex = (programIndexMapInfo.HasValue ? programIndexMapInfo.ValueRo.ProgramIndex : 0);
		programCount = _serviceImpl.GetProgramIndexMapInfoCount();
		return Result.Success;
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.ProgramRegistryServiceImpl.GetProgramInfo(LibHac.FsSrv.Impl.ProgramInfo@,System.UInt64)" />
	private Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		using ProgramRegistryImpl programRegistryImpl = new ProgramRegistryImpl(_fsServer);
		return programRegistryImpl.GetProgramInfo(out programInfo, processId);
	}
}
