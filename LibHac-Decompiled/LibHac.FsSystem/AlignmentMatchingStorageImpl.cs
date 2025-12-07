using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Contains the functions used by classes like <see cref="T:LibHac.FsSystem.AlignmentMatchingStorage`2" /> for
/// accessing an aligned <see cref="T:LibHac.Fs.IStorage" />. 
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public static class AlignmentMatchingStorageImpl
{
	public static uint GetRoundDownDifference(int value, uint alignment)
	{
		return (uint)(value - Alignment.AlignDown<int>(value, (long)alignment));
	}

	public static uint GetRoundDownDifference(long value, uint alignment)
	{
		return (uint)(value - Alignment.AlignDown<long>(value, (long)alignment));
	}

	public static uint GetRoundUpDifference(int value, uint alignment)
	{
		return (uint)(Alignment.AlignUp<int>(value, (ulong)alignment) - value);
	}

	private static uint GetRoundUpDifference(long value, uint alignment)
	{
		return (uint)(Alignment.AlignUp<long>(value, (ulong)alignment) - value);
	}

	public static Result Read([In][RequiresLocation] ref SharedRef<IStorage> storage, global::System.Span<byte> workBuffer, uint dataAlignment, uint bufferAlignment, long offset, global::System.Span<byte> destination)
	{
		return Read(storage.Get, workBuffer, dataAlignment, bufferAlignment, offset, destination);
	}

	public static Result Write([In][RequiresLocation] ref SharedRef<IStorage> storage, global::System.Span<byte> subBuffer, uint dataAlignment, uint bufferAlignment, long offset, global::System.ReadOnlySpan<byte> source)
	{
		return Write(storage.Get, subBuffer, dataAlignment, bufferAlignment, offset, source);
	}

	public static Result Read(IStorage storage, global::System.Span<byte> workBuffer, uint dataAlignment, uint bufferAlignment, long offset, global::System.Span<byte> destination)
	{
		Abort.DoAbortUnless(bufferAlignment == 1);
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		uint roundUpDifference = GetRoundUpDifference(offset, dataAlignment);
		long num = Alignment.AlignUp<long>(offset, (ulong)dataAlignment);
		long num2 = ((destination.Length < roundUpDifference) ? 0 : Alignment.AlignDown<long>(destination.Length - roundUpDifference, (long)dataAlignment));
		long num3 = ((num2 > 0) ? num : offset);
		if (num2 > 0)
		{
			Result result = storage.Read(num, destination.Slice((int)roundUpDifference, (int)num2));
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		if (offset < num3)
		{
			long offset2 = Alignment.AlignDown<long>(offset, (long)dataAlignment);
			int num4 = (int)(num3 - offset);
			Result result2 = storage.Read(offset2, workBuffer.Slice(0, (int)dataAlignment));
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			workBuffer.Slice((int)GetRoundDownDifference(offset, dataAlignment), num4).CopyTo(destination);
		}
		long num5 = num3 + num2;
		long num6 = offset + destination.Length - num5;
		while (num6 > 0)
		{
			long num7 = Alignment.AlignDown<long>(num5, (long)dataAlignment);
			long num8 = Math.Min(num7 + dataAlignment - num5, num6);
			Result result3 = storage.Read(num7, workBuffer.Slice(0, (int)dataAlignment));
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			workBuffer.Slice((int)(num5 - num7), (int)num8).CopyTo(destination.Slice((int)(num5 - offset)));
			num6 -= num8;
			num5 += num8;
		}
		return Result.Success;
	}

	public static Result Write(IStorage storage, global::System.Span<byte> workBuffer, uint dataAlignment, uint bufferAlignment, long offset, global::System.ReadOnlySpan<byte> source)
	{
		Abort.DoAbortUnless(bufferAlignment == 1);
		if (source.Length == 0)
		{
			return Result.Success;
		}
		uint roundUpDifference = GetRoundUpDifference(offset, dataAlignment);
		long num = Alignment.AlignUp<long>(offset, (ulong)dataAlignment);
		long num2 = ((source.Length < roundUpDifference) ? 0 : Alignment.AlignDown<long>(source.Length - roundUpDifference, (long)dataAlignment));
		long num3 = ((num2 > 0) ? num : offset);
		if (num2 > 0)
		{
			Result result = storage.Write(num, source.Slice((int)roundUpDifference, (int)num2));
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		if (offset < num3)
		{
			long num4 = Alignment.AlignDown<long>(offset, (long)dataAlignment);
			int num5 = (int)(num3 - offset);
			Result result2 = storage.Read(num4, workBuffer.Slice(0, (int)dataAlignment));
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			source.Slice(0, num5).CopyTo(workBuffer.Slice((int)(offset - num4)));
			result2 = storage.Write(num4, global::System.Span<byte>.op_Implicit(workBuffer.Slice(0, (int)dataAlignment)));
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
		}
		long num6 = num3 + num2;
		long num7 = offset + source.Length - num6;
		while (num7 > 0)
		{
			long num8 = Alignment.AlignDown<long>(num6, (long)dataAlignment);
			long num9 = Math.Min(num8 + dataAlignment - num6, num7);
			Result result3 = storage.Read(num8, workBuffer.Slice(0, (int)dataAlignment));
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			source.Slice((int)(num6 - offset), (int)num9).CopyTo(workBuffer.Slice((int)GetRoundDownDifference(num6, dataAlignment)));
			result3 = storage.Write(num8, global::System.Span<byte>.op_Implicit(workBuffer.Slice(0, (int)dataAlignment)));
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			num7 -= num9;
			num6 += num9;
		}
		return Result.Success;
	}
}
