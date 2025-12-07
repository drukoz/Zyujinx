using System;
using System.Runtime.CompilerServices;
using System.Threading;
using LibHac.Os;
using LibHac.Svc;

namespace LibHac.Sf;

public class NativeHandle : global::System.IDisposable
{
	[field: CompilerGenerated]
	private OsState Os
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public Handle Handle
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public bool IsManaged
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	public NativeHandle(OsState os, Handle handle)
	{
		Os = os;
		Handle = handle;
	}

	public NativeHandle(OsState os, Handle handle, bool isManaged)
	{
		Handle = handle;
		IsManaged = isManaged;
	}

	public WaitHandle GetOsHandle()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		if (IsManaged)
		{
			Os.CloseNativeHandle(Handle.Object);
		}
	}

	public void Detach()
	{
		IsManaged = false;
		Handle = default(Handle);
	}
}
