using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;
using LibHac.Sdmmc;
using LibHac.Util;

namespace LibHac.SdmmcSrv;

/// <summary>
/// Provides an <see cref="T:LibHac.Fs.IStorage" /> interface for calling the sdmmc Read and Write functions.
/// The offset and size of reads and writes must be aligned to 0x200 bytes (<see cref="F:LibHac.Sdmmc.SdmmcApi.SectorSize" />).
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class SdmmcStorage : IStorage
{
	private Port _port;

	private SdmmcApi _sdmmc;

	public SdmmcStorage(Port port, SdmmcApi sdmmc)
	{
		_port = port;
		_sdmmc = sdmmc;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		return _sdmmc.Read(destination, _port, Common.BytesToSectors(offset), Common.BytesToSectors(destination.Length)).Ret();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		long num = Alignment.AlignUp<long>(offset, 16384uL);
		int num2 = (int)(num - offset);
		int num3 = source.Length;
		if (num != offset)
		{
			int num4 = 16384 - num2;
			int num5 = Math.Min(16384, num4 + source.Length);
			using PooledBuffer pooledBuffer = new PooledBuffer(num5, 16384);
			int num6 = num5 - num4;
			source.Slice(0, num6).CopyTo(pooledBuffer.GetBuffer().Slice(num4));
			Result fsResult = SdmmcResultConverter.GetFsResult(_port, _sdmmc.Read(pooledBuffer.GetBuffer().Slice(0, num4), _port, Common.BytesToSectors(num - 16384), Common.BytesToSectors(num4)));
			if (fsResult.IsFailure())
			{
				return fsResult.Miss();
			}
			fsResult = SdmmcResultConverter.GetFsResult(_port, _sdmmc.Write(_port, Common.BytesToSectors(num - 16384), Common.BytesToSectors(num5), global::System.Span<byte>.op_Implicit(pooledBuffer.GetBuffer().Slice(0, num5))));
			if (fsResult.IsFailure())
			{
				return fsResult.Miss();
			}
			num3 -= num6;
		}
		if (num3 > 0)
		{
			Result fsResult = SdmmcResultConverter.GetFsResult(_port, _sdmmc.Write(_port, Common.BytesToSectors(num), Common.BytesToSectors(num3), source.Slice(num2, num3)));
			if (fsResult.IsFailure())
			{
				return fsResult.Miss();
			}
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForSdmmcStorage.Log();
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		uint outNumSectors;
		Result fsResult = SdmmcResultConverter.GetFsResult(_port, _sdmmc.GetDeviceMemoryCapacity(out outNumSectors, _port));
		if (fsResult.IsFailure())
		{
			return fsResult.Miss();
		}
		size = outNumSectors * 512;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
			return Result.Success;
		case OperationId.QueryRange:
			if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
			{
				return ResultFs.InvalidSize.Log();
			}
			SpanHelpers.AsStruct<QueryRangeInfo>(outBuffer).Clear();
			return Result.Success;
		default:
			return ResultFs.UnsupportedOperateRangeForSdmmcStorage.Log();
		}
	}
}
