using System;
using LibHac.Fs;

namespace LibHac.FsSystem;

/// <summary>
/// A <see cref="T:LibHac.Fs.SubStorage" /> that truncates reads and writes that extend past the end of the base storage.
/// </summary>
/// <remarks>
/// When reading and writing from a <see cref="T:LibHac.FsSystem.TruncatedSubStorage" />, the size of the base
/// storage will be checked. If needed, the size of the requested read/write will be truncated
/// to stay within the bounds of the base storage.
/// </remarks>
public class TruncatedSubStorage : SubStorage
{
	public TruncatedSubStorage()
	{
	}

	public TruncatedSubStorage(SubStorage other)
		: base(other)
	{
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		long size;
		Result size2 = BaseStorage.GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		long num = size - offset;
		long num2 = Math.Min((long)destination.Length, num);
		return base.Read(offset, destination.Slice(0, (int)num2));
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		long size;
		Result size2 = BaseStorage.GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		long num = size - offset;
		long num2 = Math.Min((long)source.Length, num);
		return base.Write(offset, source.Slice(0, (int)num2));
	}
}
