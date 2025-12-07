using System;
using LibHac.Diag.Impl;

namespace LibHac.Diag;

internal struct LogObserverGlobals
{
	public LogObserverHolder DefaultLogObserverHolder;

	public global::System.IntPtr ManagerGuard;

	public LogObserverManager Manager;
}
