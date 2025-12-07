using System;
using System.Runtime.InteropServices;

namespace LibHac.FsSystem;

[StructLayout(0, Size = 1)]
public struct ScopedThreadPriorityChanger : global::System.IDisposable
{
	public enum Mode
	{
		Absolute,
		Relative
	}

	public ScopedThreadPriorityChanger(int priority, Mode mode)
	{
	}

	public void Dispose()
	{
	}
}
