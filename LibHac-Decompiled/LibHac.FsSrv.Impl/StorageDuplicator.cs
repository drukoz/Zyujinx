using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.Impl;

public class StorageDuplicator : global::System.IDisposable
{
	private SharedRef<IStorage> _sourceFileStorage;

	private SharedRef<IStorage> _destinationFileStorage;

	private SharedRef<IFileSystem> _destinationFileSystem;

	private long _offset;

	private long _restSize;

	public StorageDuplicator([In][RequiresLocation] ref SharedRef<IStorage> sourceFileStorage, [In][RequiresLocation] ref SharedRef<IStorage> destinationFileStorage, [In][RequiresLocation] ref SharedRef<IFileSystem> destinationFileSystem)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ProcessDuplication(out long outRestSize, global::System.Span<byte> workBuffer, long sizeToProcess)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ProcessDuplication(out long outRestSize, long sizeToProcess)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
