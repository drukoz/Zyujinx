using System;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Provides an interface for reading and writing a sequence of bytes.
/// </summary>
/// <remarks><see cref="T:LibHac.Fs.Fsa.IFile" /> is similar to <see cref="T:LibHac.Fs.IStorage" />, and has a few main differences:
///
/// <para>- <see cref="T:LibHac.Fs.Fsa.IFile" /> allows an <see cref="T:LibHac.Fs.OpenMode" /> to be set that controls read, write
/// and append permissions for the file.</para>
///
/// <para>- If the <see cref="T:LibHac.Fs.Fsa.IFile" /> cannot read or write as many bytes as requested, it will read
/// or write as many bytes as it can and return that number of bytes to the caller.</para>
///
/// <para>- If <see cref="M:LibHac.Fs.Fsa.IFile.Write(System.Int64,System.ReadOnlySpan{System.Byte},LibHac.Fs.WriteOption@)" /> is called on an offset past the end of the <see cref="T:LibHac.Fs.Fsa.IFile" />,
/// the <see cref="F:LibHac.Fs.OpenMode.AllowAppend" /> mode is set and the file supports expansion,
/// the file will be expanded so that it is large enough to contain the written data.</para>
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para></remarks>
public abstract class IFile : global::System.IDisposable
{
	public virtual void Dispose()
	{
	}

	/// <summary>
	/// Reads a sequence of bytes from the current <see cref="T:LibHac.Fs.Fsa.IFile" />.
	/// </summary>
	/// <param name="bytesRead">If the operation returns successfully, The total number of bytes read into
	/// the buffer. This can be less than the size of the buffer if the IFile is too short to fulfill the request.</param>
	/// <param name="offset">The offset in the <see cref="T:LibHac.Fs.Fsa.IFile" /> at which to begin reading.</param>
	/// <param name="destination">The buffer where the read bytes will be stored.
	/// The number of bytes read will be no larger than the length of the buffer.</param>
	/// <param name="option">Options for reading from the <see cref="T:LibHac.Fs.Fsa.IFile" />.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result Read(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		if (global::System.Runtime.CompilerServices.Unsafe.IsNullRef<long>(ref bytesRead))
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (destination.IsEmpty)
		{
			bytesRead = 0L;
			return Result.Success;
		}
		if (offset < 0)
		{
			return ResultFs.OutOfRange.Log();
		}
		if (9223372036854775807L - offset < destination.Length)
		{
			return ResultFs.OutOfRange.Log();
		}
		return DoRead(out bytesRead, offset, destination, in option);
	}

	/// <summary>
	/// Reads a sequence of bytes from the current <see cref="T:LibHac.Fs.Fsa.IFile" /> with no <see cref="T:LibHac.Fs.ReadOption" />s.
	/// </summary>
	/// <param name="bytesRead">If the operation returns successfully, The total number of bytes read into
	/// the buffer. This can be less than the size of the buffer if the IFile is too short to fulfill the request.</param>
	/// <param name="offset">The offset in the <see cref="T:LibHac.Fs.Fsa.IFile" /> at which to begin reading.</param>
	/// <param name="destination">The buffer where the read bytes will be stored.
	/// The number of bytes read will be no larger than the length of the buffer.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result Read(out long bytesRead, long offset, global::System.Span<byte> destination)
	{
		ReadOption option = ReadOption.None;
		return Read(out bytesRead, offset, destination, in option);
	}

	/// <summary>
	/// Writes a sequence of bytes to the current <see cref="T:LibHac.Fs.Fsa.IFile" />.
	/// </summary>
	/// <param name="offset">The offset in the <see cref="T:LibHac.Fs.IStorage" /> at which to begin writing.</param>
	/// <param name="source">The buffer containing the bytes to be written.</param>
	/// <param name="option">Options for writing to the <see cref="T:LibHac.Fs.Fsa.IFile" />.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result Write(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		if (source.IsEmpty)
		{
			if (option.HasFlushFlag())
			{
				Result result = Flush();
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			return Result.Success;
		}
		if (offset < 0)
		{
			return ResultFs.OutOfRange.Log();
		}
		if (9223372036854775807L - offset < source.Length)
		{
			return ResultFs.OutOfRange.Log();
		}
		return DoWrite(offset, source, in option);
	}

	/// <summary>
	/// Causes any buffered data to be written to the underlying device.
	/// </summary>
	public Result Flush()
	{
		return DoFlush();
	}

	/// <summary>
	/// Sets the size of the file in bytes.
	/// </summary>
	/// <param name="size">The desired size of the file in bytes.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result SetSize(long size)
	{
		if (size < 0)
		{
			return ResultFs.OutOfRange.Log();
		}
		return DoSetSize(size);
	}

	/// <summary>
	/// Gets the number of bytes in the file.
	/// </summary>
	/// <param name="size">If the operation returns successfully, the length of the file in bytes.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result GetSize(out long size)
	{
		return DoGetSize(out size);
	}

	/// <summary>
	/// Performs various operations on the file. Used to extend the functionality of the <see cref="T:LibHac.Fs.Fsa.IFile" /> interface.
	/// </summary>
	/// <param name="outBuffer">A buffer that will contain the response from the operation.</param>
	/// <param name="operationId">The operation to be performed.</param>
	/// <param name="offset">The offset of the range to operate on.</param>
	/// <param name="size">The size of the range to operate on.</param>
	/// <param name="inBuffer">An input buffer. Size may vary depending on the operation performed.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return DoOperateRange(outBuffer, operationId, offset, size, inBuffer);
	}

	/// <summary>
	/// Performs various operations on the file. Used to extend the functionality of the <see cref="T:LibHac.Fs.Fsa.IFile" /> interface.
	/// </summary>
	/// <param name="operationId">The operation to be performed.</param>
	/// <param name="offset">The offset of the range to operate on.</param>
	/// <param name="size">The size of the range to operate on.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result OperateRange(OperationId operationId, long offset, long size)
	{
		return DoOperateRange(global::System.Span<byte>.Empty, operationId, offset, size, global::System.ReadOnlySpan<byte>.Empty);
	}

	protected Result DryRead(out long outReadSize, long offset, long size, in ReadOption option, OpenMode openMode)
	{
		UnsafeHelpers.SkipParamInit<long>(out outReadSize);
		if (!((global::System.Enum)openMode).HasFlag((global::System.Enum)OpenMode.Read))
		{
			return ResultFs.ReadUnpermitted.Log();
		}
		long size2;
		Result size3 = GetSize(out size2);
		if (size3.IsFailure())
		{
			return size3.Miss();
		}
		if (offset > size2)
		{
			return ResultFs.OutOfRange.Log();
		}
		long num = size2 - offset;
		outReadSize = Math.Min(num, size);
		return Result.Success;
	}

	protected Result DryWrite(out bool needsAppend, long offset, long size, in WriteOption option, OpenMode openMode)
	{
		UnsafeHelpers.SkipParamInit<bool>(out needsAppend);
		if (!((global::System.Enum)openMode).HasFlag((global::System.Enum)OpenMode.Write))
		{
			return ResultFs.WriteUnpermitted.Log();
		}
		long size2;
		Result size3 = GetSize(out size2);
		if (size3.IsFailure())
		{
			return size3.Miss();
		}
		needsAppend = false;
		if (size2 < offset + size)
		{
			if (!((global::System.Enum)openMode).HasFlag((global::System.Enum)OpenMode.AllowAppend))
			{
				return ResultFs.FileExtensionWithoutOpenModeAllowAppend.Log();
			}
			needsAppend = true;
		}
		return Result.Success;
	}

	protected Result DrySetSize(long size, OpenMode openMode)
	{
		if (!((global::System.Enum)openMode).HasFlag((global::System.Enum)OpenMode.Write))
		{
			return ResultFs.WriteUnpermitted.Log();
		}
		return Result.Success;
	}

	protected abstract Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option);

	protected abstract Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option);

	protected abstract Result DoFlush();

	protected abstract Result DoSetSize(long size);

	protected abstract Result DoGetSize(out long size);

	protected abstract Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer);
}
