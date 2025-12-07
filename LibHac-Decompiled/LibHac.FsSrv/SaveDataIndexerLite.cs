using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Indexes metadata for temporary save data, holding a key-value pair of types
/// <see cref="T:LibHac.Fs.SaveDataAttribute" /> and <see cref="T:LibHac.FsSrv.SaveDataIndexerValue" /> respectively. 
/// </summary>
/// <remarks>
/// Only one temporary save data may exist at a time. When a new
/// save data is added to the index, the existing key-value pair is replaced.
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para>
/// </remarks>
public class SaveDataIndexerLite : ISaveDataIndexer, global::System.IDisposable
{
	private SdkMutex _mutex;

	private ulong _nextSaveDataId;

	private Optional<SaveDataAttribute> _key;

	private SaveDataIndexerValue _value;

	public SaveDataIndexerLite()
	{
		_mutex = new SdkMutex();
		_nextSaveDataId = 4611686018427387904uL;
	}

	public void Dispose()
	{
	}

	public Result Commit()
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Rollback()
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Reset()
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			_key.Clear();
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Publish(out ulong saveDataId, in SaveDataAttribute key)
	{
		UnsafeHelpers.SkipParamInit<ulong>(out saveDataId);
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && key == _key.ValueRo)
			{
				return ResultFs.AlreadyExists.Log();
			}
			_key.Set(in key);
			saveDataId = _nextSaveDataId;
			_value = new SaveDataIndexerValue
			{
				SaveDataId = _nextSaveDataId
			};
			_nextSaveDataId++;
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Get(out SaveDataIndexerValue value, in SaveDataAttribute key)
	{
		UnsafeHelpers.SkipParamInit<SaveDataIndexerValue>(out value);
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && key == _key.ValueRo)
			{
				value = _value;
				return Result.Success;
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result PutStaticSaveDataIdIndex(in SaveDataAttribute key)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && key == _key.ValueRo)
			{
				return ResultFs.AlreadyExists.Log();
			}
			_key.Set(in key);
			_value = default(SaveDataIndexerValue);
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public bool IsRemainedReservedOnly()
	{
		return false;
	}

	public Result Delete(ulong saveDataId)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && saveDataId == _value.SaveDataId)
			{
				_key.Clear();
				return Result.Success;
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result SetSpaceId(ulong saveDataId, SaveDataSpaceId spaceId)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && saveDataId == _value.SaveDataId)
			{
				_value.SpaceId = spaceId;
				return Result.Success;
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result SetSize(ulong saveDataId, long size)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && saveDataId == _value.SaveDataId)
			{
				_value.Size = size;
				return Result.Success;
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result SetState(ulong saveDataId, SaveDataState state)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && saveDataId == _value.SaveDataId)
			{
				_value.State = state;
				return Result.Success;
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result GetKey(out SaveDataAttribute key, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<SaveDataAttribute>(out key);
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && saveDataId == _value.SaveDataId)
			{
				key = _key.ValueRo;
				return Result.Success;
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result GetValue(out SaveDataIndexerValue value, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<SaveDataIndexerValue>(out value);
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && saveDataId == _value.SaveDataId)
			{
				value = _value;
				return Result.Success;
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result SetValue(in SaveDataAttribute key, in SaveDataIndexerValue value)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue && _key.ValueRo == key)
			{
				_value = value;
				return Result.Success;
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public int GetIndexCount()
	{
		return 1;
	}

	public Result OpenSaveDataInfoReader(ref SharedRef<SaveDataInfoReaderImpl> outInfoReader)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_key.HasValue)
			{
				outInfoReader.Reset(new SaveDataIndexerLiteInfoReader(in _key.Value, in _value));
			}
			else
			{
				outInfoReader.Reset(new SaveDataIndexerLiteInfoReader());
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	Result ISaveDataIndexer.Publish(out ulong saveDataId, in SaveDataAttribute key)
	{
		return Publish(out saveDataId, in key);
	}

	Result ISaveDataIndexer.Get(out SaveDataIndexerValue value, in SaveDataAttribute key)
	{
		return Get(out value, in key);
	}

	Result ISaveDataIndexer.PutStaticSaveDataIdIndex(in SaveDataAttribute key)
	{
		return PutStaticSaveDataIdIndex(in key);
	}

	Result ISaveDataIndexer.SetValue(in SaveDataAttribute key, in SaveDataIndexerValue value)
	{
		return SetValue(in key, in value);
	}
}
