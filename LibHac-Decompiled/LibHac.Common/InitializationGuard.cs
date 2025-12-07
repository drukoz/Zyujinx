using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace LibHac.Common;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
internal readonly ref struct InitializationGuard
{
	[Flags]
	private enum InitStatus : byte
	{
		Complete = 1,
		Pending = 2,
		Waiting = 4
	}

	private readonly Ref<global::System.IntPtr> _guard;

	private readonly object _mutex;

	private const byte GuardBitComplete = 1;

	public bool IsInitialized => _mutex == null;

	[MethodImpl(256)]
	public InitializationGuard(ref global::System.IntPtr guard, object mutex)
	{
		if (IsGuardInitialized(guard) || !AcquireGuard(ref guard, mutex))
		{
			this = default(InitializationGuard);
			return;
		}
		_guard = new Ref<global::System.IntPtr>(ref guard);
		_mutex = mutex;
	}

	[MethodImpl(256)]
	public void Dispose()
	{
		if (!IsInitialized)
		{
			ReleaseGuard(ref _guard.Value, _mutex);
		}
	}

	public static bool AcquireGuard(ref global::System.IntPtr guard, object mutex)
	{
		if (SpanHelpers.AsByteSpan<global::System.IntPtr>(ref guard)[0] == 1)
		{
			return false;
		}
		return AcquireInitByte(ref global::System.Runtime.CompilerServices.Unsafe.As<byte, InitStatus>(ref SpanHelpers.AsByteSpan<global::System.IntPtr>(ref guard)[1]), mutex);
	}

	public static void ReleaseGuard(ref global::System.IntPtr guard, object mutex)
	{
		SpanHelpers.AsByteSpan<global::System.IntPtr>(ref guard)[0] = 1;
		ReleaseInitByte(ref global::System.Runtime.CompilerServices.Unsafe.As<byte, InitStatus>(ref SpanHelpers.AsByteSpan<global::System.IntPtr>(ref guard)[1]), mutex);
	}

	private static bool AcquireInitByte(ref InitStatus initByte, object mutex)
	{
		lock (mutex)
		{
			while (((global::System.Enum)initByte).HasFlag((global::System.Enum)InitStatus.Pending))
			{
				initByte |= InitStatus.Waiting;
				Monitor.Wait(mutex);
			}
			if (initByte == InitStatus.Complete)
			{
				return false;
			}
			initByte = InitStatus.Pending;
			return true;
		}
	}

	private static void ReleaseInitByte(ref InitStatus initByte, object mutex)
	{
		lock (mutex)
		{
			bool num = ((global::System.Enum)initByte).HasFlag((global::System.Enum)InitStatus.Waiting);
			initByte = InitStatus.Complete;
			if (num)
			{
				Monitor.PulseAll(mutex);
			}
		}
	}

	private static bool IsGuardInitialized(global::System.IntPtr guard)
	{
		return ((nint)guard & 1) != 0;
	}
}
