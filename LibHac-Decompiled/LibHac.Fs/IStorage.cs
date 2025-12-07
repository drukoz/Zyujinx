using System;
using System.Runtime.CompilerServices;
using LibHac.Util;

namespace LibHac.Fs;

/// <summary>
/// Provides an interface for reading and writing a sequence of bytes.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public abstract class IStorage : global::System.IDisposable
{
	public virtual void Dispose()
	{
	}

	/// <summary>
	/// Reads a sequence of bytes from the current <see cref="T:LibHac.Fs.IStorage" />.
	/// </summary>
	/// <param name="offset">The offset in the <see cref="T:LibHac.Fs.IStorage" /> at which to begin reading.</param>
	/// <param name="destination">The buffer where the read bytes will be stored.
	/// The number of bytes read will be equal to the length of the buffer.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public abstract Result Read(long offset, global::System.Span<byte> destination);

	/// <summary>
	/// Writes a sequence of bytes to the current <see cref="T:LibHac.Fs.IStorage" />.
	/// </summary>
	/// <param name="offset">The offset in the <see cref="T:LibHac.Fs.IStorage" /> at which to begin writing.</param>
	/// <param name="source">The buffer containing the bytes to be written.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public abstract Result Write(long offset, global::System.ReadOnlySpan<byte> source);

	/// <summary>
	/// Causes any buffered data to be written to the underlying device.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public abstract Result Flush();

	/// <summary>
	/// Sets the size of the current <see cref="T:LibHac.Fs.IStorage" />.
	/// </summary>
	/// <param name="size">The desired size of the <see cref="T:LibHac.Fs.IStorage" /> in bytes.</param>
	public abstract Result SetSize(long size);

	/// <summary>
	/// Gets the number of bytes in the <see cref="T:LibHac.Fs.IStorage" />.
	/// </summary>
	/// <param name="size">If the operation returns successfully, the length of the file in bytes.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public abstract Result GetSize(out long size);

	/// <summary>
	/// Performs various operations on the storage. Used to extend the functionality of the <see cref="T:LibHac.Fs.IStorage" /> interface.
	/// </summary>
	/// <param name="outBuffer">A buffer that will contain the response from the operation.</param>
	/// <param name="operationId">The operation to be performed.</param>
	/// <param name="offset">The offset of the range to operate on.</param>
	/// <param name="size">The size of the range to operate on.</param>
	/// <param name="inBuffer">An input buffer. Size may vary depending on the operation performed.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public abstract Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer);

	/// <summary>
	/// Performs various operations on the storage. Used to extend the functionality of the <see cref="T:LibHac.Fs.IStorage" /> interface.
	/// </summary>
	/// <param name="operationId">The operation to be performed.</param>
	/// <param name="offset">The offset of the range to operate on.</param>
	/// <param name="size">The size of the range to operate on.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	[MethodImpl(256)]
	public Result OperateRange(OperationId operationId, long offset, long size)
	{
		return OperateRange(global::System.Span<byte>.Empty, operationId, offset, size, global::System.ReadOnlySpan<byte>.Empty);
	}

	public static Result CheckAccessRange(long offset, long size, long totalSize)
	{
		if (offset < 0)
		{
			return ResultFs.InvalidOffset.Log();
		}
		if (size < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (!IntUtil.CanAddWithoutOverflow<long>(offset, size))
		{
			return ResultFs.OutOfRange.Log();
		}
		if (size + offset > totalSize)
		{
			return ResultFs.OutOfRange.Log();
		}
		return Result.Success;
	}

	public static Result CheckAccessRange(long offset, ulong size, long totalSize)
	{
		Result result = CheckAccessRange(offset, (long)size, totalSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result CheckOffsetAndSize(long offset, long size)
	{
		if (offset < 0)
		{
			return ResultFs.InvalidOffset.Log();
		}
		if (size < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (!IntUtil.CanAddWithoutOverflow<long>(offset, size))
		{
			return ResultFs.OutOfRange.Log();
		}
		return Result.Success;
	}

	public static Result CheckOffsetAndSize(long offset, ulong size)
	{
		Result result = CheckOffsetAndSize(offset, (long)size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result CheckOffsetAndSizeWithResult(long offset, long size, Result resultOnFailure)
	{
		if (CheckOffsetAndSize(offset, size).IsFailure())
		{
			return resultOnFailure.Log();
		}
		return Result.Success;
	}

	public static Result CheckOffsetAndSizeWithResult(long offset, ulong size, Result resultOnFailure)
	{
		if (CheckOffsetAndSize(offset, size).IsFailure())
		{
			return resultOnFailure.Log();
		}
		return Result.Success;
	}
}
