using System;
using LibHac.Os;

namespace LibHac.FsSystem;

internal struct PooledBufferGlobals
{
	public SdkMutexType HeapMutex;

	public long SizeHeapFreePeak;

	public global::System.Memory<byte> HeapBuffer;

	public long CountRetried;

	public long CountReduceAllocation;

	public long CountFailedIdealAllocationOnAsyncAccess;

	public void Initialize()
	{
		HeapMutex = new SdkMutexType();
	}
}
