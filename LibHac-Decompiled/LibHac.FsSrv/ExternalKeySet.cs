using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Spl;

namespace LibHac.FsSrv;

public class ExternalKeySet
{
	private readonly object _locker = new object();

	[field: CompilerGenerated]
	private Dictionary<RightsId, AccessKey> ExternalKeys
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	} = new Dictionary<RightsId, AccessKey>();


	public Result Add(RightsId rightsId, AccessKey key)
	{
		lock (_locker)
		{
			AccessKey accessKey = default(AccessKey);
			if (ExternalKeys.TryGetValue(rightsId, ref accessKey))
			{
				if (key == accessKey)
				{
					return Result.Success;
				}
				return ResultFs.NcaExternalKeyInconsistent.Log();
			}
			ExternalKeys.Add(rightsId, key);
		}
		return Result.Success;
	}

	public Result Get(RightsId rightsId, out AccessKey key)
	{
		lock (_locker)
		{
			if (ExternalKeys.TryGetValue(rightsId, ref key))
			{
				return Result.Success;
			}
			return ResultFs.NcaExternalKeyUnregistered.Log();
		}
	}

	public bool Contains(RightsId rightsId)
	{
		lock (_locker)
		{
			return ExternalKeys.ContainsKey(rightsId);
		}
	}

	public bool Remove(RightsId rightsId)
	{
		lock (_locker)
		{
			return ExternalKeys.Remove(rightsId);
		}
	}

	public void Clear()
	{
		lock (_locker)
		{
			ExternalKeys.Clear();
		}
	}

	public List<ValueTuple<RightsId, AccessKey>> ToList()
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		lock (_locker)
		{
			List<ValueTuple<RightsId, AccessKey>> val = new List<ValueTuple<RightsId, AccessKey>>(ExternalKeys.Count);
			Enumerator<RightsId, AccessKey> enumerator = ExternalKeys.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					KeyValuePair<RightsId, AccessKey> current = enumerator.Current;
					val.Add(new ValueTuple<RightsId, AccessKey>(current.Key, current.Value));
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
			return val;
		}
	}

	public void TrimExcess()
	{
		TrimExcess(0);
	}

	public void TrimExcess(int capacity)
	{
		lock (_locker)
		{
			int num = Math.Max(capacity, ExternalKeys.Count);
			ExternalKeys.TrimExcess(num);
		}
	}

	public void EnsureCapacity(int capacity)
	{
		ExternalKeys.EnsureCapacity(capacity);
	}
}
