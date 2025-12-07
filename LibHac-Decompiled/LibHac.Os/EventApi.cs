using System;

namespace LibHac.Os;

public static class EventApi
{
	public static void InitializeEvent(this OsState os, ref EventType eventType, bool signaled, EventClearMode clearMode)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void FinalizeEvent(this OsState os, ref EventType eventType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void SignalEvent(this OsState os, ref EventType eventType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void WaitEvent(this OsState os, ref EventType eventType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool TryWaitEvent(this OsState os, ref EventType eventType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool TimedWaitEvent(this OsState os, ref EventType eventType, TimeSpan timeout)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void ClearEvent(this OsState os, ref EventType eventType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void InitializeMultiWaitHolder(this OsState os, ref MultiWaitHolderType multiWaitHolder, ref EventType eventType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
