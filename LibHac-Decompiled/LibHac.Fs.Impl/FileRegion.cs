using System;
using LibHac.Diag;
using LibHac.Util;

namespace LibHac.Fs.Impl;

public readonly struct FileRegion
{
	public readonly long Offset;

	public readonly long Size;

	public FileRegion(long offset, long size)
	{
		Offset = offset;
		Size = size;
		Abort.DoAbortUnless(size >= 0);
	}

	public long GetEndOffset()
	{
		return Offset + Size;
	}

	public bool Includes(FileRegion other)
	{
		if (Offset <= other.Offset)
		{
			return other.GetEndOffset() <= GetEndOffset();
		}
		return false;
	}

	public bool Intersects(FileRegion other)
	{
		return HasIntersection(this, other);
	}

	public FileRegion GetIntersection(FileRegion other)
	{
		return GetIntersection(this, other);
	}

	public FileRegion ExpandAndAlign(uint alignment)
	{
		long num = Alignment.AlignDown<long>(Offset, (long)alignment);
		long size = Alignment.AlignUp<long>(GetEndOffset(), (ulong)alignment) - num;
		return new FileRegion(num, size);
	}

	public FileRegion ShrinkAndAlign(uint alignment)
	{
		long num = Alignment.AlignUp<long>(Offset, (ulong)alignment);
		long size = Alignment.AlignDown<long>(GetEndOffset(), (long)alignment) - num;
		return new FileRegion(num, size);
	}

	public FileRegion GetEndRegionWithSizeLimit(long size)
	{
		if (size >= Size)
		{
			return this;
		}
		return new FileRegion(GetEndOffset() - size, size);
	}

	public static bool HasIntersection(FileRegion region1, FileRegion region2)
	{
		if (region1.GetEndOffset() >= region2.Offset)
		{
			return region2.GetEndOffset() >= region1.Offset;
		}
		return false;
	}

	public static FileRegion GetIntersection(FileRegion region1, FileRegion region2)
	{
		if (!region1.Intersects(region2))
		{
			return default(FileRegion);
		}
		long num = Math.Max(region1.Offset, region2.Offset);
		long size = Math.Min(region1.GetEndOffset(), region2.GetEndOffset()) - num;
		return new FileRegion(num, size);
	}

	public static FileRegion GetInclusion(FileRegion region1, FileRegion region2)
	{
		long num = Math.Min(region1.Offset, region2.Offset);
		long size = Math.Max(region1.GetEndOffset(), region2.GetEndOffset()) - num;
		return new FileRegion(num, size);
	}
}
