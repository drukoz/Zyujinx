using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;

namespace LibHac.Tools.FsSystem;

public static class StorageExtensions
{
	public static IStorage Slice(this IStorage storage, long start)
	{
		storage.GetSize(out var size).ThrowIfFailure();
		if (size == -1)
		{
			return storage.Slice(start, size);
		}
		return storage.Slice(start, size - start);
	}

	public static IStorage Slice(this IStorage storage, long start, long length)
	{
		return storage.Slice(start, length, leaveOpen: true);
	}

	public static IStorage Slice(this IStorage storage, long start, long length, bool leaveOpen)
	{
		if (!leaveOpen)
		{
			return new SubStorage(storage, start, length);
		}
		SharedRef<IStorage> baseStorage = new SharedRef<IStorage>(storage);
		try
		{
			return new SubStorage(ref baseStorage, start, length);
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public static Stream AsStream(this IStorage storage)
	{
		return (Stream)(object)new StorageStream(storage, (FileAccess)3, leaveOpen: true);
	}

	public static Stream AsStream(this IStorage storage, FileAccess access)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		return (Stream)(object)new StorageStream(storage, access, leaveOpen: true);
	}

	public static Stream AsStream(this IStorage storage, FileAccess access, bool keepOpen)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		return (Stream)(object)new StorageStream(storage, access, keepOpen);
	}

	public static IFile AsFile(this IStorage storage, OpenMode mode)
	{
		return new StorageFile(storage, mode);
	}

	public static void CopyTo(this IStorage input, IStorage output, IProgressReport progress = null, int bufferSize = 81920)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		input.GetSize(out var size).ThrowIfFailure();
		output.GetSize(out var size2).ThrowIfFailure();
		long num = Math.Min(size, size2);
		if (num < 0)
		{
			throw new ArgumentException("Storage must have an explicit length");
		}
		progress?.SetTotal(num);
		long num2 = 0L;
		RentedArray<byte> rentedArray = new RentedArray<byte>(bufferSize);
		try
		{
			int num3 = rentedArray.Array.Length;
			while (num > 0)
			{
				int num4 = (int)Math.Min((long)num3, num);
				global::System.Span<byte> span = MemoryExtensions.AsSpan<byte>(rentedArray.Array, 0, num4);
				input.Read(num2, span);
				output.Write(num2, global::System.Span<byte>.op_Implicit(span));
				num -= num4;
				num2 += num4;
				progress?.ReportAdd(num4);
			}
			progress?.SetTotal(0L);
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	public static void Fill(this IStorage input, byte value, IProgressReport progress = null)
	{
		input.GetSize(out var size).ThrowIfFailure();
		input.Fill(value, 0L, size, progress);
	}

	public static void Fill(this IStorage input, byte value, long offset, long count, IProgressReport progress = null)
	{
		if (count > 1024)
		{
			input.FillLarge(value, offset, count, progress);
			return;
		}
		global::System.Span<byte> span = stackalloc byte[(int)count];
		span.Fill(value);
		input.Write(offset, global::System.Span<byte>.op_Implicit(span));
	}

	private static void FillLarge(this IStorage input, byte value, long offset, long count, IProgressReport progress = null)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		long num = count;
		if (num < 0)
		{
			throw new ArgumentException("Storage must have an explicit length");
		}
		progress?.SetTotal(num);
		long num2 = offset;
		RentedArray<byte> rentedArray = new RentedArray<byte>(16384);
		try
		{
			int num3 = rentedArray.Array.Length;
			MemoryExtensions.AsSpan<byte>(rentedArray.Array, 0, (int)Math.Min(num, (long)num3)).Fill(value);
			while (num > 0)
			{
				int num4 = (int)Math.Min((long)num3, num);
				global::System.Span<byte> span = MemoryExtensions.AsSpan<byte>(rentedArray.Array, 0, num4);
				input.Write(num2, global::System.Span<byte>.op_Implicit(span));
				num -= num4;
				num2 += num4;
				progress?.ReportAdd(num4);
			}
			progress?.SetTotal(0L);
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	public static void WriteAllBytes(this IStorage input, string filename, IProgressReport progress = null)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected O, but got Unknown
		input.GetSize(out var size).ThrowIfFailure();
		FileStream val = new FileStream(filename, (FileMode)2, (FileAccess)2);
		try
		{
			input.CopyToStream((Stream)(object)val, size, progress);
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}

	public static byte[] ToArray(this IStorage storage)
	{
		if (storage == null)
		{
			return global::System.Array.Empty<byte>();
		}
		storage.GetSize(out var size).ThrowIfFailure();
		byte[] array = new byte[size];
		storage.CopyTo(new MemoryStorage(array));
		return array;
	}

	public static T[] ToArray<T>(this IStorage storage) where T : unmanaged
	{
		if (storage == null)
		{
			return global::System.Array.Empty<T>();
		}
		storage.GetSize(out var size).ThrowIfFailure();
		T[] array = new T[size / global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>()];
		global::System.Span<byte> destination = MemoryMarshal.Cast<T, byte>(MemoryExtensions.AsSpan<T>(array));
		storage.Read(0L, destination);
		return array;
	}

	public static void CopyToStream(this IStorage input, Stream output, long length, IProgressReport progress = null, int bufferSize = 32768)
	{
		long num = length;
		long num2 = 0L;
		RentedArray<byte> rentedArray = new RentedArray<byte>(bufferSize);
		try
		{
			int num3 = rentedArray.Array.Length;
			progress?.SetTotal(length);
			while (num > 0)
			{
				int num4 = (int)Math.Min((long)num3, num);
				input.Read(num2, MemoryExtensions.AsSpan<byte>(rentedArray.Array, 0, num4));
				output.Write(rentedArray.Array, 0, num4);
				num -= num4;
				num2 += num4;
				progress?.ReportAdd(num4);
			}
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	public static void CopyToStream(this IStorage input, Stream output, int bufferSize = 32768)
	{
		input.GetSize(out var size).ThrowIfFailure();
		input.CopyToStream(output, size, null, bufferSize);
	}

	public static IStorage AsStorage(this Stream stream)
	{
		if (stream == null)
		{
			return null;
		}
		return new StreamStorage(stream, leaveOpen: true);
	}

	public static IStorage AsStorage(this Stream stream, bool keepOpen)
	{
		if (stream == null)
		{
			return null;
		}
		return new StreamStorage(stream, keepOpen);
	}

	public static IStorage AsStorage(this Stream stream, long start)
	{
		if (stream == null)
		{
			return null;
		}
		return new StreamStorage(stream, leaveOpen: true).Slice(start);
	}

	public static IStorage AsStorage(this Stream stream, long start, int length)
	{
		if (stream == null)
		{
			return null;
		}
		return new StreamStorage(stream, leaveOpen: true).Slice(start, length);
	}

	public static IStorage AsStorage(this Stream stream, long start, int length, bool keepOpen)
	{
		if (stream == null)
		{
			return null;
		}
		return new StreamStorage(stream, keepOpen).Slice(start, length);
	}
}
