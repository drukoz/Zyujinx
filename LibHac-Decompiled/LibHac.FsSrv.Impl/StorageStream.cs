using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

public class StorageStream : IStream, ISource, global::System.IDisposable, ISink
{
	private SharedRef<IStorage> _baseStorage;

	private long _size;

	private long _position;

	public StorageStream([In][RequiresLocation] ref SharedRef<IStorage> storage)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Pull(out ulong outBytesRead, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetRestRawDataSize(out long outSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsEnd()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Push(global::System.ReadOnlySpan<byte> data)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
