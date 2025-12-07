using System.Runtime.CompilerServices;
using LibHac.Os.Impl;

namespace LibHac.Os;

public static class MemoryFenceApi
{
	[MethodImpl(256)]
	public static void FenceMemoryStoreStore()
	{
		MemoryFence.FenceMemoryStoreStore();
	}

	[MethodImpl(256)]
	public static void FenceMemoryStoreLoad()
	{
		MemoryFence.FenceMemoryStoreLoad();
	}

	[MethodImpl(256)]
	public static void FenceMemoryStoreAny()
	{
		MemoryFence.FenceMemoryStoreAny();
	}

	[MethodImpl(256)]
	public static void FenceMemoryLoadStore()
	{
		MemoryFence.FenceMemoryLoadStore();
	}

	[MethodImpl(256)]
	public static void FenceMemoryLoadLoad()
	{
		MemoryFence.FenceMemoryLoadLoad();
	}

	[MethodImpl(256)]
	public static void FenceMemoryLoadAny()
	{
		MemoryFence.FenceMemoryLoadAny();
	}

	[MethodImpl(256)]
	public static void FenceMemoryAnyStore()
	{
		MemoryFence.FenceMemoryAnyStore();
	}

	[MethodImpl(256)]
	public static void FenceMemoryAnyLoad()
	{
		MemoryFence.FenceMemoryAnyLoad();
	}

	[MethodImpl(256)]
	public static void FenceMemoryAnyAny()
	{
		MemoryFence.FenceMemoryAnyAny();
	}
}
