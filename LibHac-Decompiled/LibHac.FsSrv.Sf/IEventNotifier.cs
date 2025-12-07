using System;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface IEventNotifier : global::System.IDisposable
{
	Result GetEventHandle(out NativeHandle handle);
}
