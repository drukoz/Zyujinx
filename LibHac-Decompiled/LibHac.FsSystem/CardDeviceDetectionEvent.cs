using System;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSystem;

internal class CardDeviceDetectionEvent : IEventNotifier, global::System.IDisposable
{
	private CardDeviceDetectionEventManager _eventManager;

	public CardDeviceDetectionEvent(CardDeviceDetectionEventManager eventManager)
	{
		_eventManager = eventManager;
	}

	public void Dispose()
	{
		_eventManager?.Unlink(this);
		_eventManager = null;
	}

	public Result GetEventHandle(out NativeHandle handle)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
