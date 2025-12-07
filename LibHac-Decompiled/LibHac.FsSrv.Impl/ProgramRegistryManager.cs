using System;
using System.Collections.Generic;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Ncm;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Handles adding, removing, and accessing <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" /> from the <see cref="T:LibHac.FsSrv.ProgramRegistryImpl" />.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class ProgramRegistryManager : global::System.IDisposable
{
	private LinkedList<ProgramInfo> _programInfoList;

	private SdkMutexType _mutex;

	private FileSystemServer _fsServer;

	public ProgramRegistryManager(FileSystemServer fsServer)
	{
		_programInfoList = new LinkedList<ProgramInfo>();
		_mutex = new SdkMutexType();
		_fsServer = fsServer;
	}

	public void Dispose()
	{
	}

	/// <summary>
	/// Registers a program with information about that program in the program registry.
	/// </summary>
	/// <param name="processId">The process ID of the program.</param>
	/// <param name="programId">The <see cref="T:LibHac.Ncm.ProgramId" /> of the program.</param>
	/// <param name="storageId">The <see cref="T:LibHac.Ncm.StorageId" /> where the program is located.</param>
	/// <param name="accessControlData">The FS access control data header located in the program's ACI.</param>
	/// <param name="accessControlDescriptor">The FS access control descriptor located in the program's ACID.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidArgument" />: The process ID is already registered.</returns>
	public Result RegisterProgram(ulong processId, ProgramId programId, StorageId storageId, global::System.ReadOnlySpan<byte> accessControlData, global::System.ReadOnlySpan<byte> accessControlDescriptor)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		ProgramInfo programInfo = new ProgramInfo(_fsServer, processId, programId, storageId, accessControlData, accessControlDescriptor);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Enumerator<ProgramInfo> enumerator = _programInfoList.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					if (enumerator.Current.Contains(processId))
					{
						return ResultFs.InvalidArgument.Log();
					}
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
			_programInfoList.AddLast(programInfo);
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Unregisters the program with the specified process ID.
	/// </summary>
	/// <param name="processId">The process ID of the program to unregister.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidArgument" />: The process ID is not registered.</returns>
	public Result UnregisterProgram(ulong processId)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (LinkedListNode<ProgramInfo> val = _programInfoList.First; val != null; val = val.Next)
			{
				if (val.Value.Contains(processId))
				{
					_programInfoList.Remove(val);
					return Result.Success;
				}
			}
			return ResultFs.InvalidArgument.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Gets the <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" /> associated with the specified process ID.
	/// </summary>
	/// <param name="programInfo">If the method returns successfully, contains the <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" />
	/// associated with the specified process ID.</param>
	/// <param name="processId">The process ID of the <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" /> to get.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.ProgramInfoNotFound" />: The <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" /> was not found.</returns>
	public Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_fsServer.IsInitialProgram(processId))
			{
				programInfo = ProgramInfo.GetProgramInfoForInitialProcess(_fsServer);
				return Result.Success;
			}
			Enumerator<ProgramInfo> enumerator = _programInfoList.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					ProgramInfo current = enumerator.Current;
					if (current.Contains(processId))
					{
						programInfo = current;
						return Result.Success;
					}
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
			UnsafeHelpers.SkipParamInit<ProgramInfo>(out programInfo);
			return ResultFs.ProgramInfoNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Gets the <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" /> associated with the specified program ID.
	/// </summary>
	/// <param name="programInfo">If the method returns successfully, contains the <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" />
	/// associated with the specified program ID.</param>
	/// <param name="programId">The program ID of the <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" /> to get.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.ProgramInfoNotFound" />: The <see cref="T:LibHac.FsSrv.Impl.ProgramInfo" /> was not found.</returns>
	public Result GetProgramInfoByProgramId(out ProgramInfo programInfo, ulong programId)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Enumerator<ProgramInfo> enumerator = _programInfoList.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					ProgramInfo current = enumerator.Current;
					if (current.ProgramId.Value == programId)
					{
						programInfo = current;
						return Result.Success;
					}
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
			UnsafeHelpers.SkipParamInit<ProgramInfo>(out programInfo);
			return ResultFs.ProgramInfoNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
