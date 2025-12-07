using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.GcSrv;

/// <summary>
/// An adapter that directly translates <see cref="T:LibHac.FsSrv.Sf.IStorage" /> sf calls to <see cref="T:LibHac.Fs.IStorage" /> calls with no checks
/// or validations.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal abstract class GameCardStorageInterfaceAdapter : LibHac.FsSrv.Sf.IStorage, global::System.IDisposable
{
	private SharedRef<LibHac.Fs.IStorage> _baseStorage;

	protected GameCardStorageInterfaceAdapter([In][RequiresLocation] ref SharedRef<LibHac.Fs.IStorage> baseStorage)
	{
		_baseStorage = SharedRef<LibHac.Fs.IStorage>.CreateCopy(ref baseStorage);
	}

	public virtual void Dispose()
	{
		_baseStorage.Destroy();
	}

	public virtual Result Read(long offset, OutBuffer destination, long size)
	{
		return _baseStorage.Get.Read(offset, destination.Buffer.Slice(0, (int)size)).Ret();
	}

	public virtual Result Write(long offset, InBuffer source, long size)
	{
		return _baseStorage.Get.Write(offset, source.Buffer.Slice(0, (int)size)).Ret();
	}

	public virtual Result Flush()
	{
		return _baseStorage.Get.Flush().Ret();
	}

	public virtual Result SetSize(long size)
	{
		return _baseStorage.Get.SetSize(size).Ret();
	}

	public virtual Result GetSize(out long size)
	{
		return _baseStorage.Get.GetSize(out size).Ret();
	}

	public virtual Result OperateRange(out QueryRangeInfo rangeInfo, int operationId, long offset, long size)
	{
		UnsafeHelpers.SkipParamInit<QueryRangeInfo>(out rangeInfo);
		return _baseStorage.Get.OperateRange(SpanHelpers.AsByteSpan(ref rangeInfo), (OperationId)operationId, offset, size, global::System.ReadOnlySpan<byte>.Empty).Ret();
	}
}
