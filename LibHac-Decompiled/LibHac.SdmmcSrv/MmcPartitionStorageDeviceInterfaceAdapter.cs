using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Sdmmc;
using LibHac.Sf;

namespace LibHac.SdmmcSrv;

/// <summary>
/// An adapter that directly translates <see cref="T:LibHac.FsSrv.Sf.IStorage" /> sf calls to <see cref="T:LibHac.Fs.IStorage" /> calls with no checks
/// or validations.
/// </summary>
/// <remarks><para>The Mmc*PartitionStorageDevice classes inherit both from <see cref="T:LibHac.SdmmcSrv.SdmmcStorageInterfaceAdapter" />
/// and <see cref="T:LibHac.SdmmcSrv.MmcPartitionStorageDevice" />. Because C# doesn't have multiple inheritance, we make a copy of the
/// <see cref="T:LibHac.SdmmcSrv.SdmmcStorageInterfaceAdapter" /> class that inherits from <see cref="T:LibHac.SdmmcSrv.MmcPartitionStorageDevice" />.
/// This class must mirror any changes made to <see cref="T:LibHac.SdmmcSrv.SdmmcStorageInterfaceAdapter" />.</para>
/// <para>Based on nnSdk 16.2.0 (FS 16.0.0)</para></remarks>
internal abstract class MmcPartitionStorageDeviceInterfaceAdapter : MmcPartitionStorageDevice, IStorageDevice, LibHac.FsSrv.Sf.IStorage, global::System.IDisposable
{
	private readonly LibHac.Fs.IStorage _baseStorage;

	protected MmcPartitionStorageDeviceInterfaceAdapter(LibHac.Fs.IStorage baseStorage, LibHac.Sdmmc.MmcPartition partition, [In][RequiresLocation] ref SharedRef<ISdmmcDeviceManager> manager, uint handle, SdmmcApi sdmmc)
		: base(partition, ref manager, handle, sdmmc)
	{
		_baseStorage = baseStorage;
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
