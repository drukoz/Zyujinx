using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.SdmmcSrv;

/// <summary>
/// An adapter that directly translates <see cref="T:LibHac.FsSrv.Sf.IStorage" /> sf calls to <see cref="T:LibHac.Fs.IStorage" /> calls with no checks
/// or validations.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class SdmmcStorageInterfaceAdapter : LibHac.FsSrv.Sf.IStorage, global::System.IDisposable
{
	private LibHac.Fs.IStorage _baseStorage;

	public SdmmcStorageInterfaceAdapter(LibHac.Fs.IStorage baseStorage)
	{
		_baseStorage = baseStorage;
	}

	public virtual void Dispose()
	{
	}

	public virtual Result Read(long offset, OutBuffer destination, long size)
	{
		return _baseStorage.Read(offset, destination.Buffer.Slice(0, (int)size)).Ret();
	}

	public virtual Result Write(long offset, InBuffer source, long size)
	{
		return _baseStorage.Write(offset, source.Buffer.Slice(0, (int)size)).Ret();
	}

	public virtual Result Flush()
	{
		return _baseStorage.Flush().Ret();
	}

	public virtual Result SetSize(long size)
	{
		return _baseStorage.SetSize(size).Ret();
	}

	public virtual Result GetSize(out long size)
	{
		return _baseStorage.GetSize(out size).Ret();
	}

	public virtual Result OperateRange(out QueryRangeInfo rangeInfo, int operationId, long offset, long size)
	{
		UnsafeHelpers.SkipParamInit<QueryRangeInfo>(out rangeInfo);
		return _baseStorage.OperateRange(SpanHelpers.AsByteSpan(ref rangeInfo), (OperationId)operationId, offset, size, global::System.ReadOnlySpan<byte>.Empty).Ret();
	}
}
