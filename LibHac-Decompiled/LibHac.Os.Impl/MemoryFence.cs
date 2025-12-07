using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.X86;
using System.Threading;

namespace LibHac.Os.Impl;

public static class MemoryFence
{
	[MethodImpl(256)]
	public static void FenceMemoryStoreStore()
	{
		if (Sse.IsSupported)
		{
			Sse.StoreFence();
		}
		else
		{
			Thread.MemoryBarrier();
		}
	}

	[MethodImpl(256)]
	public static void FenceMemoryStoreLoad()
	{
		if (Sse2.IsSupported)
		{
			Sse2.MemoryFence();
		}
		else
		{
			Thread.MemoryBarrier();
		}
	}

	[MethodImpl(256)]
	public static void FenceMemoryStoreAny()
	{
		if (Sse2.IsSupported)
		{
			Sse2.MemoryFence();
		}
		else
		{
			Thread.MemoryBarrier();
		}
	}

	[MethodImpl(256)]
	public static void FenceMemoryLoadStore()
	{
		if (Sse2.IsSupported)
		{
			Sse2.MemoryFence();
		}
		else
		{
			Thread.MemoryBarrier();
		}
	}

	[MethodImpl(256)]
	public static void FenceMemoryLoadLoad()
	{
		if (Sse2.IsSupported)
		{
			Sse2.LoadFence();
		}
		else
		{
			Thread.MemoryBarrier();
		}
	}

	[MethodImpl(256)]
	public static void FenceMemoryLoadAny()
	{
		if (Sse2.IsSupported)
		{
			Sse2.MemoryFence();
		}
		else
		{
			Thread.MemoryBarrier();
		}
	}

	[MethodImpl(256)]
	public static void FenceMemoryAnyStore()
	{
		if (Sse2.IsSupported)
		{
			Sse2.MemoryFence();
		}
		else
		{
			Thread.MemoryBarrier();
		}
	}

	[MethodImpl(256)]
	public static void FenceMemoryAnyLoad()
	{
		if (Sse2.IsSupported)
		{
			Sse2.MemoryFence();
		}
		else
		{
			Thread.MemoryBarrier();
		}
	}

	[MethodImpl(256)]
	public static void FenceMemoryAnyAny()
	{
		if (Sse2.IsSupported)
		{
			Sse2.MemoryFence();
		}
		else
		{
			Thread.MemoryBarrier();
		}
	}
}
