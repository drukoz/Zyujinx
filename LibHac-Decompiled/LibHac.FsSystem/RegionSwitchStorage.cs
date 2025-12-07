using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem;

/// <summary>
/// Takes a <see cref="T:LibHac.FsSystem.RegionSwitchStorage.Region" /> and two base <see cref="T:LibHac.Fs.IStorage" />s upon construction. Requests inside
/// the provided <see cref="T:LibHac.FsSystem.RegionSwitchStorage.Region" /> will be forwarded to one <see cref="T:LibHac.Fs.IStorage" />, and requests outside
/// will be forwarded to the other.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class RegionSwitchStorage : IStorage
{
	public struct Region
	{
		public long Offset;

		public long Size;
	}

	private SharedRef<IStorage> _insideRegionStorage;

	private SharedRef<IStorage> _outsideRegionStorage;

	private Region _region;

	public RegionSwitchStorage([In][RequiresLocation] ref SharedRef<IStorage> insideRegionStorage, [In][RequiresLocation] ref SharedRef<IStorage> outsideRegionStorage, Region region)
	{
		_insideRegionStorage = SharedRef<IStorage>.CreateCopy(ref insideRegionStorage);
		_outsideRegionStorage = SharedRef<IStorage>.CreateCopy(ref outsideRegionStorage);
		_region = region;
	}

	public override void Dispose()
	{
		_insideRegionStorage.Destroy();
		_outsideRegionStorage.Destroy();
		base.Dispose();
	}

	/// <summary>
	/// Checks if the requested range is inside or outside the <see cref="T:LibHac.FsSystem.RegionSwitchStorage.Region" />.
	/// </summary>
	/// <param name="currentSize">The size past the start of the range until entering or exiting the <see cref="T:LibHac.FsSystem.RegionSwitchStorage.Region" />.</param>
	/// <param name="offset">The offset of the range to check.</param>
	/// <param name="size">The size of the range to check.</param>
	/// <returns><see langword="true" /> the start of the range is inside the <see cref="T:LibHac.FsSystem.RegionSwitchStorage.Region" />;
	/// otherwise <see langword="false" />.</returns>
	private bool CheckRegions(out long currentSize, long offset, long size)
	{
		if (_region.Offset > offset)
		{
			if (offset + size < _region.Offset)
			{
				currentSize = size;
			}
			else
			{
				currentSize = _region.Offset - offset;
			}
			return false;
		}
		if (_region.Offset + _region.Size > offset)
		{
			if (offset + size < _region.Offset + _region.Size)
			{
				currentSize = size;
			}
			else
			{
				currentSize = _region.Offset + _region.Size - offset;
			}
			return true;
		}
		currentSize = size;
		return false;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		long currentSize;
		for (int i = 0; i < destination.Length; i += (int)currentSize)
		{
			if (CheckRegions(out currentSize, offset + i, destination.Length - i))
			{
				Result result = _insideRegionStorage.Get.Read(offset + i, destination.Slice(i, (int)currentSize));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				Result result2 = _outsideRegionStorage.Get.Read(offset + i, destination.Slice(i, (int)currentSize));
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
			}
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		long currentSize;
		for (int i = 0; i < source.Length; i += (int)currentSize)
		{
			if (CheckRegions(out currentSize, offset + i, source.Length - i))
			{
				Result result = _insideRegionStorage.Get.Write(offset + i, source.Slice(i, (int)currentSize));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				Result result2 = _outsideRegionStorage.Get.Write(offset + i, source.Slice(i, (int)currentSize));
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
			}
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		Result result = _insideRegionStorage.Get.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _outsideRegionStorage.Get.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result GetSize(out long size)
	{
		Result size2 = _insideRegionStorage.Get.GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		Result result = _insideRegionStorage.Get.SetSize(size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _outsideRegionStorage.Get.SetSize(size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
		{
			Result result3 = _insideRegionStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			result3 = _outsideRegionStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			return Result.Success;
		}
		case OperationId.QueryRange:
		{
			QueryRangeInfo reference = default(QueryRangeInfo);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<QueryRangeInfo>(ref reference);
			reference.Clear();
			QueryRangeInfo reference2 = default(QueryRangeInfo);
			long currentSize;
			for (long num = 0L; num < size; num += currentSize)
			{
				global::System.Runtime.CompilerServices.Unsafe.SkipInit<QueryRangeInfo>(ref reference2);
				if (CheckRegions(out currentSize, offset + num, size - num))
				{
					Result result = _insideRegionStorage.Get.OperateRange(SpanHelpers.AsByteSpan(ref reference2), operationId, offset + num, currentSize, inBuffer);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				else
				{
					Result result2 = _outsideRegionStorage.Get.OperateRange(SpanHelpers.AsByteSpan(ref reference2), operationId, offset + num, currentSize, inBuffer);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
				}
				reference.Merge(in reference2);
			}
			SpanHelpers.AsByteSpan(ref reference).CopyTo(outBuffer);
			return Result.Success;
		}
		default:
			return ResultFs.UnsupportedOperateRangeForRegionSwitchStorage.Log();
		}
	}
}
