using System.Threading;
using LibHac.Os.Impl;

namespace LibHac.Os;

public static class MultipleWait
{
	private static MultiWaitImpl GetMultiWaitImpl(MultiWaitType multiWait)
	{
		return multiWait.Impl;
	}

	private static MultiWaitHolderType CastToMultiWaitHolder(MultiWaitHolderBase holderBase)
	{
		return holderBase.Holder;
	}

	public static void InitializeMultiWait(this OsState os, MultiWaitType multiWait)
	{
		multiWait.Impl = new MultiWaitImpl(os, multiWait);
		multiWait.IsWaiting = false;
		MemoryFenceApi.FenceMemoryStoreStore();
		multiWait.CurrentState = MultiWaitType.State.Initialized;
	}

	public static void FinalizeMultiWait(this OsState os, MultiWaitType multiWait)
	{
		MultiWaitImpl multiWaitImpl = GetMultiWaitImpl(multiWait);
		multiWait.CurrentState = MultiWaitType.State.NotInitialized;
		multiWaitImpl.Dispose();
	}

	public static MultiWaitHolderType WaitAny(this OsState os, MultiWaitType multiWait)
	{
		MultiWaitImpl multiWaitImpl = GetMultiWaitImpl(multiWait);
		multiWait.IsWaiting = true;
		MemoryFenceApi.FenceMemoryStoreAny();
		MultiWaitHolderType result = CastToMultiWaitHolder(multiWaitImpl.WaitAny());
		MemoryFenceApi.FenceMemoryAnyStore();
		multiWait.IsWaiting = false;
		return result;
	}

	public static MultiWaitHolderType TryWaitAny(this OsState os, MultiWaitType multiWait)
	{
		MultiWaitImpl multiWaitImpl = GetMultiWaitImpl(multiWait);
		multiWait.IsWaiting = true;
		MemoryFenceApi.FenceMemoryStoreAny();
		MultiWaitHolderType result = CastToMultiWaitHolder(multiWaitImpl.TryWaitAny());
		MemoryFenceApi.FenceMemoryAnyStore();
		multiWait.IsWaiting = false;
		return result;
	}

	public static MultiWaitHolderType TimedWaitAny(this OsState os, MultiWaitType multiWait, TimeSpan timeout)
	{
		MultiWaitImpl multiWaitImpl = GetMultiWaitImpl(multiWait);
		multiWait.IsWaiting = true;
		MemoryFenceApi.FenceMemoryStoreAny();
		MultiWaitHolderType result = CastToMultiWaitHolder(multiWaitImpl.TimedWaitAny(timeout));
		MemoryFenceApi.FenceMemoryAnyStore();
		multiWait.IsWaiting = false;
		return result;
	}

	public static void FinalizeMultiWaitHolder(this OsState os, MultiWaitHolderType holder)
	{
		_ = holder.Impl.HolderBase;
	}

	public static void LinkMultiWaitHolder(this OsState os, MultiWaitType multiWait, MultiWaitHolderType holder)
	{
		MultiWaitImpl multiWaitImpl = GetMultiWaitImpl(multiWait);
		MultiWaitHolderBase holderBase = holder.Impl.HolderBase;
		MemoryFenceApi.FenceMemoryLoadAny();
		multiWaitImpl.PushBackToList(holderBase);
		holderBase.SetMultiWait(multiWaitImpl);
	}

	public static void UnlinkMultiWaitHolder(this OsState os, MultiWaitHolderType holder)
	{
		MultiWaitHolderBase holderBase = holder.Impl.HolderBase;
		MemoryFenceApi.FenceMemoryLoadAny();
		holderBase.GetMultiWait().EraseFromList(holderBase);
		holderBase.SetMultiWait(null);
	}

	public static void UnlinkAllMultiWaitHolder(this OsState os, MultiWaitType multiWait)
	{
		MultiWaitImpl multiWaitImpl = GetMultiWaitImpl(multiWait);
		MemoryFenceApi.FenceMemoryLoadAny();
		multiWaitImpl.EraseAllFromList();
	}

	public static void MoveAllMultiWaitHolder(this OsState os, MultiWaitType dest, MultiWaitType source)
	{
		MultiWaitImpl multiWaitImpl = GetMultiWaitImpl(dest);
		MultiWaitImpl multiWaitImpl2 = GetMultiWaitImpl(source);
		MemoryFenceApi.FenceMemoryLoadAny();
		MemoryFenceApi.FenceMemoryLoadAny();
		multiWaitImpl.MoveAllFromOther(multiWaitImpl2);
	}

	public static void SetMultiWaitHolderUserData(this OsState os, MultiWaitHolderType holder, object userData)
	{
		holder.UserData = userData;
	}

	public static object GetMultiWaitHolderUserData(this OsState os, MultiWaitHolderType holder)
	{
		return holder.UserData;
	}

	public static void InitializeMultiWaitHolder(this OsState os, MultiWaitHolderType holder, WaitHandle handle)
	{
		holder.Impl = new MultiWaitHolderImpl(new MultiWaitHolderOfNativeHandle(handle));
		holder.UserData = null;
	}
}
