using System;

namespace LibHac.Fs.Fsa;

public interface IUnmountHookInvoker : global::System.IDisposable
{
	void Invoke();
}
