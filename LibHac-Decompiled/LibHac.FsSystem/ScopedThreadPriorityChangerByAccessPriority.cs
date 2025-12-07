using System;

namespace LibHac.FsSystem;

public struct ScopedThreadPriorityChangerByAccessPriority : global::System.IDisposable
{
	public enum AccessMode
	{
		Read,
		Write
	}

	private ScopedThreadPriorityChanger _scopedChanger;

	public ScopedThreadPriorityChangerByAccessPriority(AccessMode mode)
	{
		_scopedChanger = new ScopedThreadPriorityChanger(GetThreadPriorityByAccessPriority(mode), ScopedThreadPriorityChanger.Mode.Absolute);
	}

	public void Dispose()
	{
		_scopedChanger.Dispose();
	}

	private static int GetThreadPriorityByAccessPriority(AccessMode mode)
	{
		return 0;
	}
}
