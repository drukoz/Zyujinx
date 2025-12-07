namespace LibHac.Fs.Impl;

internal readonly struct IdentifyAccessLogHandle
{
	public readonly object Handle;

	private IdentifyAccessLogHandle(object handle)
	{
		Handle = handle;
	}

	public static IdentifyAccessLogHandle MakeHandle(object handle)
	{
		return new IdentifyAccessLogHandle(handle);
	}
}
