using System;

namespace LibHac.FsSystem.Buffers;

public struct ScopedBufferManagerContextRegistration : global::System.IDisposable
{
	private BufferManagerContext _oldContext;

	public ScopedBufferManagerContextRegistration()
	{
		_oldContext = BufferManagerUtility.GetBufferManagerContext();
	}

	public void Dispose()
	{
		BufferManagerUtility.RegisterBufferManagerContext(in _oldContext);
	}
}
