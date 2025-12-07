using System;
using LibHac.FsSrv;
using LibHac.Os;

namespace LibHac.FsSystem;

public static class PooledBufferGlobalMethods
{
	public static bool IsPooledBuffer(global::System.ReadOnlySpan<byte> buffer)
	{
		return false;
	}

	public static long GetPooledBufferRetriedCount(this FileSystemServer fsSrv)
	{
		return fsSrv.Globals.PooledBuffer.CountRetried;
	}

	public static long GetPooledBufferReduceAllocationCount(this FileSystemServer fsSrv)
	{
		return fsSrv.Globals.PooledBuffer.CountReduceAllocation;
	}

	public static long GetPooledBufferFailedIdealAllocationCountOnAsyncAccess(this FileSystemServer fsSrv)
	{
		return fsSrv.Globals.PooledBuffer.CountFailedIdealAllocationOnAsyncAccess;
	}

	public static long GetPooledBufferFreeSizePeak(this FileSystemServer fsSrv)
	{
		ref PooledBufferGlobals pooledBuffer = ref fsSrv.Globals.PooledBuffer;
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref pooledBuffer.HeapMutex);
		try
		{
			return pooledBuffer.SizeHeapFreePeak;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static void ClearPooledBufferPeak(this FileSystemServer fsSrv)
	{
		ref PooledBufferGlobals pooledBuffer = ref fsSrv.Globals.PooledBuffer;
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref pooledBuffer.HeapMutex);
		try
		{
			pooledBuffer.CountRetried = 0L;
			pooledBuffer.CountReduceAllocation = 0L;
			pooledBuffer.CountFailedIdealAllocationOnAsyncAccess = 0L;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static bool IsAdditionalDeviceAddress(global::System.ReadOnlySpan<byte> buffer)
	{
		return false;
	}

	/// <summary>
	/// Checks if the provided buffer is located at a "device address".
	/// </summary>
	/// <param name="buffer">The buffer to check.</param>
	/// <returns><see langword="true" /> if this is a device address; otherwise <see langword="false" />.</returns>
	/// <remarks>A device address is one that is either located in the pooled buffer heap
	/// or in any of the registered additional device address ranges.</remarks>
	public static bool IsDeviceAddress(global::System.ReadOnlySpan<byte> buffer)
	{
		if (!IsPooledBuffer(buffer))
		{
			return IsAdditionalDeviceAddress(buffer);
		}
		return true;
	}
}
