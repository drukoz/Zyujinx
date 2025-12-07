using System;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSystem;

public class DummyEventNotifier : IEventNotifier, global::System.IDisposable
{
	public void Dispose()
	{
	}

	public Result GetEventHandle(out NativeHandle handle)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
