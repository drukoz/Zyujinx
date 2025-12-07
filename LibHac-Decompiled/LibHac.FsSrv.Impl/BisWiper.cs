using System;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

internal class BisWiper : IWiper, global::System.IDisposable
{
	public BisWiper(NativeHandle memoryHandle, ulong memorySize)
	{
	}

	public Result Startup(out long spaceToWipe)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Process(out long remainingSpaceToWipe)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result CreateWiper(ref UniqueRef<IWiper> outWiper, NativeHandle memoryHandle, ulong memorySize)
	{
		outWiper.Reset(new BisWiper(memoryHandle, memorySize));
		return Result.Success;
	}

	public void Dispose()
	{
	}
}
