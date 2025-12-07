using System;
using LibHac.Common.FixedArrays;
using LibHac.Diag;
using LibHac.Fs.Shim;
using LibHac.Os;

namespace LibHac.FsSrv;

/// <summary>
/// Manages a key-value list of debug settings.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public class DebugConfigurationServiceImpl : global::System.IDisposable
{
	public struct Configuration
	{
		public bool IsDisabled;
	}

	private struct Entry
	{
		public uint Key;

		public long Value;
	}

	private Configuration _config;

	private Array4<Entry> _entries;

	private SdkMutexType _mutex;

	public DebugConfigurationServiceImpl(in Configuration config)
	{
		_config = config;
		_mutex = new SdkMutexType();
	}

	public void Dispose()
	{
	}

	public void Register(uint key, long value)
	{
		Abort.DoAbortUnless(key != 0);
		if (_config.IsDisabled)
		{
			return;
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (int i = 0; i < _entries.Length; i++)
			{
				if (_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[i].Key == key)
				{
					_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[i].Value = value;
					return;
				}
			}
			for (int j = 0; j < _entries.Length; j++)
			{
				if (_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[j].Key == 0)
				{
					_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[j].Key = key;
					_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[j].Value = value;
					return;
				}
			}
			Abort.DoAbort();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void Unregister(uint key)
	{
		Abort.DoAbortUnless(key != 0);
		if (_config.IsDisabled)
		{
			return;
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (int i = 0; i < _entries.Length; i++)
			{
				if (_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[i].Key == key)
				{
					_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[i].Key = 0u;
					_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[i].Value = 0L;
					break;
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public long Get(DebugOptionKey key, long defaultValue)
	{
		Abort.DoAbortUnless(key != (DebugOptionKey)0u);
		if (_config.IsDisabled)
		{
			return defaultValue;
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (int i = 0; i < _entries.Length; i++)
			{
				if (_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[i].Key == (uint)key)
				{
					return _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<Entry>, Entry>(ref _entries, 4)[i].Value;
				}
			}
			return defaultValue;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
