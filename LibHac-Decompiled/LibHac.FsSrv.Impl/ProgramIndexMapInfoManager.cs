using System;
using System.Collections.Generic;
using LibHac.Fs;
using LibHac.Ncm;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Keeps track of the program IDs and program indexes of each program in a multi-program application.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class ProgramIndexMapInfoManager : global::System.IDisposable
{
	private delegate bool EntrySelector(in ProgramIndexMapInfo candidate);

	private LinkedList<ProgramIndexMapInfo> _mapEntries;

	private SdkMutexType _mutex;

	public ProgramIndexMapInfoManager()
	{
		_mapEntries = new LinkedList<ProgramIndexMapInfo>();
		_mutex = new SdkMutexType();
	}

	public void Dispose()
	{
		Clear();
	}

	/// <summary>
	/// Unregisters any previously registered program index map info and registers the provided map info.
	/// </summary>
	/// <param name="programIndexMapInfo">The program map info entries to register.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result Reset(global::System.ReadOnlySpan<ProgramIndexMapInfo> programIndexMapInfo)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			ClearImpl();
			bool flag = false;
			try
			{
				for (int i = 0; i < programIndexMapInfo.Length; i++)
				{
					ProgramIndexMapInfo programIndexMapInfo2 = default(ProgramIndexMapInfo);
					programIndexMapInfo2.ProgramId = ((ProgramIndexMapInfo)programIndexMapInfo[i]).ProgramId;
					programIndexMapInfo2.MainProgramId = ((ProgramIndexMapInfo)programIndexMapInfo[i]).MainProgramId;
					programIndexMapInfo2.ProgramIndex = ((ProgramIndexMapInfo)programIndexMapInfo[i]).ProgramIndex;
					ProgramIndexMapInfo programIndexMapInfo3 = programIndexMapInfo2;
					_mapEntries.AddLast(programIndexMapInfo3);
				}
				flag = true;
				return Result.Success;
			}
			finally
			{
				if (!flag)
				{
					ClearImpl();
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Unregisters all currently registered program index map info.
	/// </summary>
	public void Clear()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			ClearImpl();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Gets the <see cref="T:LibHac.Fs.ProgramIndexMapInfo" /> associated with the specified program ID.
	/// </summary>
	/// <param name="programId">The program ID of the map info to get.</param>
	/// <returns>If the program ID was found, the <see cref="T:LibHac.Fs.ProgramIndexMapInfo" /> associated
	/// with that ID; otherwise, <see langword="null" />.</returns>
	public Optional<ProgramIndexMapInfo> Get(ProgramId programId)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return GetImpl(delegate(in ProgramIndexMapInfo x)
			{
				return x.ProgramId == programId;
			});
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Gets the <see cref="T:LibHac.Ncm.ProgramId" /> of the program with index <paramref name="programIndex" /> in the
	/// multi-program app <paramref name="programId" /> is part of.
	/// </summary>
	/// <param name="programId">A program ID in the multi-program app to query.</param>
	/// <param name="programIndex">The index of the program to get.</param>
	/// <returns>If the program exists, the ID of the program with the specified index,
	/// otherwise <see cref="P:LibHac.Ncm.ProgramId.InvalidId" /></returns>
	public ProgramId GetProgramId(ProgramId programId, byte programIndex)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Optional<ProgramIndexMapInfo> programIndexMapInfo = GetImpl(delegate(in ProgramIndexMapInfo x)
			{
				return x.ProgramId == programId;
			});
			if (!programIndexMapInfo.HasValue)
			{
				return ProgramId.InvalidId;
			}
			Optional<ProgramIndexMapInfo> impl = GetImpl(delegate(in ProgramIndexMapInfo x)
			{
				return x.MainProgramId == programIndexMapInfo.Value.MainProgramId && x.ProgramIndex == programIndex;
			});
			if (!impl.HasValue)
			{
				return ProgramId.InvalidId;
			}
			return impl.Value.ProgramId;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Gets the number of currently registered programs,
	/// </summary>
	/// <returns>The number of registered programs.</returns>
	public int GetProgramCount()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return _mapEntries.Count;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public ProgramId GetApplicationProgramId(ProgramId programId)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Optional<ProgramIndexMapInfo> impl = GetImpl(delegate(in ProgramIndexMapInfo x)
			{
				return x.ProgramId == programId;
			});
			if (!impl.HasValue)
			{
				return ProgramId.InvalidId;
			}
			return new ProgramId(impl.Value.MainProgramId.Value + impl.Value.ProgramIndex);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private Optional<ProgramIndexMapInfo> GetImpl(EntrySelector selector)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		Optional<ProgramIndexMapInfo> result = default(Optional<ProgramIndexMapInfo>);
		Enumerator<ProgramIndexMapInfo> enumerator = _mapEntries.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				ProgramIndexMapInfo candidate = enumerator.Current;
				if (selector(in candidate))
				{
					result.Set(default(ProgramIndexMapInfo));
					result.Value.ProgramId = candidate.ProgramId;
					result.Value.MainProgramId = candidate.MainProgramId;
					result.Value.ProgramIndex = candidate.ProgramIndex;
					break;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return result;
	}

	private void ClearImpl()
	{
		_mapEntries.Clear();
	}
}
