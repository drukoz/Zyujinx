using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSystem;

public class Bitmap : global::System.IDisposable
{
	public struct Iterator
	{
		public uint Index;
	}

	private const int IterateCacheSize = 128;

	private const uint BlockSize = 8u;

	private const uint BitmapSizeAlignment = 32u;

	private uint _bitCount;

	private SubStorage _storage;

	public Bitmap()
	{
		_bitCount = 0u;
	}

	public void Dispose()
	{
		_storage?.Dispose();
		_storage = null;
	}

	public static long QuerySize(uint bitCount)
	{
		return Alignment.AlignUp<uint>(bitCount, 32uL);
	}

	public void Initialize(uint bitCount, SubStorage bitmapStorage)
	{
		_bitCount = bitCount;
		_storage = bitmapStorage;
	}

	public static Result Format(uint bitCount, SubStorage storage)
	{
		global::System.Span<byte> span = stackalloc byte[128];
		span.Clear();
		long num = QuerySize(bitCount);
		long num2 = 0L;
		while (num != 0L)
		{
			int num3 = (int)Math.Min((long)span.Length, num);
			Result result = storage.Write(num2, global::System.Span<byte>.op_Implicit(span.Slice(0, num3)));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num -= num3;
			num2 += num3;
		}
		return Result.Success;
	}

	public static Result Expand(uint bitCountOld, uint bitCountNew, SubStorage storage)
	{
		global::System.Span<byte> span = stackalloc byte[128];
		long num = QuerySize(bitCountOld);
		long num2 = QuerySize(bitCountNew);
		if (num2 > num)
		{
			span.Clear();
			long num3 = num2 - num;
			long num4 = num;
			while (num3 != 0L)
			{
				int num5 = (int)Math.Min((long)span.Length, num3);
				Result result = storage.Write(num4, global::System.Span<byte>.op_Implicit(span.Slice(0, num5)));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				num3 -= num5;
				num4 += num5;
			}
		}
		return Result.Success;
	}

	public Result IterateBegin(ref Iterator it, uint index)
	{
		it.Index = index;
		return Result.Success;
	}

	private Result ReadBlock(global::System.Span<byte> buffer, uint index)
	{
		uint num = Alignment.AlignDown<uint>(index, 32L);
		Result result = _storage.Read(num / 8u, buffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result IterateNext(out uint outZeroCount, out uint outOneCount, ref Iterator it)
	{
		return LimitedIterateNext(out outZeroCount, out outOneCount, ref it, 0u, 0u).Ret();
	}

	public Result LimitedIterateNext(out uint outZeroCount, out uint outOneCount, ref Iterator it, uint maxZeroCount, uint maxOneCount)
	{
		Assert.SdkNotNullOut<uint>(out outZeroCount, "outZeroCount", "LimitedIterateNext", "/_/src/LibHac/FsSystem/Bitmap.cs", 128);
		Assert.SdkNotNullOut<uint>(out outOneCount, "outOneCount", "LimitedIterateNext", "/_/src/LibHac/FsSystem/Bitmap.cs", 129);
		outZeroCount = 0u;
		outOneCount = 0u;
		if (it.Index >= _bitCount)
		{
			return Result.Success;
		}
		global::System.Span<byte> span = stackalloc byte[128];
		uint num = 0u;
		bool flag = true;
		bool flag2 = false;
		while (it.Index < _bitCount)
		{
			int num2 = (int)Math.Min((Alignment.AlignUp<uint>(_bitCount, 32uL) - Alignment.AlignDown<uint>(it.Index, 32L)) / 8u, 128u);
			Result result = ReadBlock(span.Slice(0, num2), it.Index);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			for (int i = 0; i < num2; i += 4)
			{
				uint num3 = BitmapUtils.ReadU32(global::System.Span<byte>.op_Implicit(span), i);
				uint num4 = it.Index % 32u;
				num3 <<= (int)num4;
				int num5 = 0;
				if (num == 0)
				{
					num5 = BitmapUtils.CountLeadingZeros(num3);
					if (num5 != 0)
					{
						flag = true;
					}
					else
					{
						num5 = BitmapUtils.CountLeadingOnes(num3);
						if (num5 != 0)
						{
							flag = false;
						}
					}
				}
				else if (flag)
				{
					num5 = BitmapUtils.CountLeadingZeros(num3);
					if (num5 == 0)
					{
						outZeroCount = num;
						flag2 = true;
						break;
					}
				}
				else
				{
					num5 = BitmapUtils.CountLeadingOnes(num3);
					if (num5 == 0)
					{
						outOneCount = num;
						flag2 = true;
						break;
					}
				}
				flag2 = false;
				if (num5 >= 32 - num4)
				{
					num5 = (int)(32 - num4);
				}
				else
				{
					flag2 = true;
				}
				int num6 = (int)(_bitCount - it.Index);
				if (num5 >= num6)
				{
					num5 = num6;
					flag2 = true;
				}
				num += (uint)num5;
				it.Index += (uint)num5;
				if (flag)
				{
					if (maxZeroCount != 0 && num >= maxZeroCount)
					{
						it.Index -= num - maxZeroCount;
						num = maxZeroCount;
						flag2 = true;
					}
				}
				else if (maxOneCount != 0 && num >= maxOneCount)
				{
					it.Index -= num - maxOneCount;
					num = maxOneCount;
					flag2 = true;
				}
				if (flag2)
				{
					if (flag)
					{
						outZeroCount = num;
					}
					else
					{
						outOneCount = num;
					}
					break;
				}
			}
			if (flag2)
			{
				break;
			}
		}
		return Result.Success;
	}

	public Result Reverse(uint index, uint count)
	{
		if (index + count > _bitCount)
		{
			return ResultFs.InvalidBitmapIndex.Log();
		}
		uint num = count;
		uint num2 = count;
		uint num3 = index % 32u;
		global::System.Span<byte> span = stackalloc byte[4];
		while (num != 0)
		{
			Result result = _storage.Read(4 * (num2 / 32u), span);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			uint num4 = BitmapUtils.ReadU32(global::System.Span<byte>.op_Implicit(span), 0);
			uint num5 = ((num < 32) ? ((uint)(~((1 << (int)(32 - num)) - 1))) : 4294967295u);
			if (num3 != 0)
			{
				num5 >>= (int)num3;
			}
			BitmapUtils.WriteU32(span, 0, num4 ^ num5);
			result = _storage.Write(4 * (num2 / 32u), global::System.Span<byte>.op_Implicit(span));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += 32 - num3;
			num = ((num + num3 > 32) ? (num - (32 - num3)) : 0u);
			num3 = 0u;
		}
		return Result.Success;
	}

	public Result Clear()
	{
		global::System.Span<byte> span = stackalloc byte[128];
		global::System.Span<byte> span2 = stackalloc byte[128];
		span.Clear();
		long num = QuerySize(_bitCount);
		long num2 = 0L;
		while (num != 0L)
		{
			int num3 = (int)Math.Min((long)span.Length, num);
			Result result = _storage.Read(num2, span2.Slice(0, num3));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (!span2.Slice(0, num3).IsZeros())
			{
				result = _storage.Write(num2, global::System.Span<byte>.op_Implicit(span.Slice(0, num3)));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			num -= num3;
			num2 += num3;
		}
		return Result.Success;
	}

	private Result GetBitmap32(out uint outValue, uint index)
	{
		Assert.SdkRequiresNotNullOut<uint>(out outValue, "outValue", "GetBitmap32", "/_/src/LibHac/FsSystem/Bitmap.cs", 340);
		global::System.Span<byte> span = stackalloc byte[4];
		Result result = ReadBlock(span, index);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outValue = global::System.Runtime.CompilerServices.Unsafe.As<byte, uint>(ref MemoryMarshal.GetReference<byte>(span));
		return Result.Success;
	}

	private Result GetBit(out bool outValue, uint index)
	{
		Assert.SdkRequiresNotNullOut<bool>(out outValue, "outValue", "GetBit", "/_/src/LibHac/FsSystem/Bitmap.cs", 354);
		global::System.Span<byte> span = stackalloc byte[4];
		if (index >= _bitCount)
		{
			return ResultFs.InvalidBitmapIndex.Log();
		}
		Result result = ReadBlock(span, index);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		uint num = global::System.Runtime.CompilerServices.Unsafe.As<byte, uint>(ref MemoryMarshal.GetReference<byte>(span)) << (int)index;
		outValue = (num & 0x80000000u) != 0;
		return Result.Success;
	}
}
