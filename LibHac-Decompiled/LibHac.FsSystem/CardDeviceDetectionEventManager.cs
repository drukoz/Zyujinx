using System;
using System.Collections.Generic;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.Os;

namespace LibHac.FsSystem;

/// <summary>
/// Base class for classes that manage registering events and signaling them when a card device is inserted or removed.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class CardDeviceDetectionEventManager : global::System.IDisposable
{
	protected class CallbackArguments
	{
		public CardDeviceDetectionEventManager EventManager;

		public SdkMutex Mutex;
	}

	private LinkedList<CardDeviceDetectionEvent> _events;

	private SdkMutex _mutex;

	protected CallbackArguments CallbackArgs;

	public CardDeviceDetectionEventManager()
	{
		_events = new LinkedList<CardDeviceDetectionEvent>();
		_mutex = new SdkMutex();
		CallbackArgs = new CallbackArguments
		{
			EventManager = this,
			Mutex = _mutex
		};
	}

	public virtual void Dispose()
	{
	}

	public Result CreateDetectionEvent(ref SharedRef<IEventNotifier> outDetectionEvent)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			CardDeviceDetectionEvent cardDeviceDetectionEvent = new CardDeviceDetectionEvent(this);
			using SharedRef<IEventNotifier> sharedRef = new SharedRef<IEventNotifier>(cardDeviceDetectionEvent);
			if (!sharedRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInDeviceDetectionEventManagerA.Log();
			}
			_events.AddLast(cardDeviceDetectionEvent);
			outDetectionEvent.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void Unlink(CardDeviceDetectionEvent detectionEvent)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			_events.Remove(detectionEvent);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void SignalAll()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Enumerator<CardDeviceDetectionEvent> enumerator = _events.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					_ = enumerator.Current;
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected static void DetectionEventCallback(object args)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		Abort.DoAbortUnless(args is CallbackArguments, "Invalid device detection callback arguments type.");
		CallbackArguments callbackArguments = (CallbackArguments)args;
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref callbackArguments.Mutex);
		try
		{
			Enumerator<CardDeviceDetectionEvent> enumerator = callbackArguments.EventManager._events.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					_ = enumerator.Current;
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
