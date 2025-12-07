using System;
using System.Runtime.CompilerServices;
using System.Threading;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Mem;

namespace LibHac.FsSystem.Buffers;

internal static class BufferManagerUtility
{
	public delegate bool IsValidBufferFunction(in Buffer buffer);

	private const int RetryWait = 10;

	[ThreadStatic]
	private static BufferManagerContext _context;

	public static Result DoContinuouslyUntilBufferIsAllocated(Func<Result> function, Func<Result> onFailure, [CallerMemberName] string callerName = "")
	{
		int num = 1;
		Result result;
		while (true)
		{
			result = function.Invoke();
			if (!ResultFs.BufferAllocationFailed.Includes(result))
			{
				break;
			}
			if (1 > num || num > 10)
			{
				_ = num % 100;
			}
			Result result2 = onFailure.Invoke();
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			Thread.Sleep(10);
			num++;
		}
		return result;
	}

	public static Result DoContinuouslyUntilBufferIsAllocated(Func<Result> function, [CallerMemberName] string callerName = "")
	{
		return DoContinuouslyUntilBufferIsAllocated(function, () => Result.Success, callerName);
	}

	public static void RegisterBufferManagerContext(in BufferManagerContext context)
	{
		_context = context;
	}

	public static ref BufferManagerContext GetBufferManagerContext()
	{
		return ref _context;
	}

	public static void EnableBlockingBufferManagerAllocation()
	{
		GetBufferManagerContext().SetNeedBlocking(needsBlocking: true);
	}

	public static Result AllocateBufferUsingBufferManagerContext(out Buffer outBuffer, IBufferManager bufferManager, int size, IBufferManager.BufferAttribute attribute, IsValidBufferFunction isValidBuffer, [CallerMemberName] string callerName = "")
	{
		Assert.SdkNotNullOut<Buffer>(out outBuffer, "outBuffer", "AllocateBufferUsingBufferManagerContext", "/_/src/LibHac/FsSystem/Buffers/BufferManagerUtility.cs", 97);
		outBuffer = default(Buffer);
		Buffer tempBuffer = default(Buffer);
		if (!GetBufferManagerContext().IsNeedBlocking())
		{
			Result result = AllocateBufferImpl();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else
		{
			Result result2 = DoContinuouslyUntilBufferIsAllocated(AllocateBufferImpl, "AllocateBufferUsingBufferManagerContext");
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
		}
		outBuffer = tempBuffer;
		return Result.Success;
		Result AllocateBufferImpl()
		{
			Buffer buffer = bufferManager.AllocateBuffer(size, attribute);
			if (!isValidBuffer(in buffer))
			{
				if (!buffer.IsNull)
				{
					bufferManager.DeallocateBuffer(buffer);
				}
				return ResultFs.BufferAllocationFailed.Log();
			}
			tempBuffer = buffer;
			return Result.Success;
		}
	}
}
