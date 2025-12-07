using LibHac.Fs;

namespace LibHac.FsSystem;

public class FileSystemBufferManagerSet
{
	public IBufferManager[] Buffers;

	public FileSystemBufferManagerSet()
	{
		Buffers = new IBufferManager[7];
	}
}
