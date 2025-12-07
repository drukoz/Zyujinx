namespace LibHac.FsSystem.Buffers;

public struct BufferManagerContext
{
	private bool _needsBlocking;

	public bool IsNeedBlocking()
	{
		return _needsBlocking;
	}

	public void SetNeedBlocking(bool needsBlocking)
	{
		_needsBlocking = needsBlocking;
	}
}
