using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Fs;

/// <summary>
/// Presents a subsection of a base IStorage as a new IStorage.
/// </summary>
/// <remarks>
/// <para>A SubStorage presents a sub-range of an IStorage as a separate IStorage.</para>
///
/// <para>The SubStorage doesn't check if the offset and size provided are actually in the base storage.
/// GetSize will return the size given to the SubStorage at initialization and will not query
/// the base storage's size.</para>
///
/// <para>A SubStorage is non-resizable by default. <see cref="M:LibHac.Fs.SubStorage.SetResizable(System.Boolean)" /> may be used to mark
/// the SubStorage as resizable. The SubStorage may only be resized if the end of the SubStorage
/// is located at the end of the base storage. When resizing the SubStorage, the base storage
/// will be resized to the appropriate length.</para>
/// <para>Based on nnSdk 14.3.0 (FS 14.1.0)</para>
/// </remarks>
public class SubStorage : IStorage
{
	private SharedRef<IStorage> _sharedBaseStorage;

	protected IStorage BaseStorage;

	private long _offset;

	private long _size;

	private bool _isResizable;

	/// <summary>
	/// Creates an uninitialized <see cref="T:LibHac.Fs.SubStorage" />. It must be initialized with <see cref="M:LibHac.Fs.SubStorage.Set(LibHac.Fs.SubStorage)" /> before using.
	/// </summary>
	public SubStorage()
	{
		BaseStorage = null;
		_offset = 0L;
		_size = 0L;
		_isResizable = false;
	}

	/// <summary>
	/// Initializes a new <see cref="T:LibHac.Fs.SubStorage" /> as a copy of <paramref name="other" />.
	/// <paramref name="other" /> will not be disposed when the created <see cref="T:LibHac.Fs.SubStorage" /> is disposed.
	/// </summary>
	/// <param name="other">The <see cref="T:LibHac.Fs.SubStorage" /> to create a copy of.</param>
	public SubStorage(SubStorage other)
	{
		BaseStorage = other.BaseStorage;
		_offset = other._offset;
		_size = other._size;
		_isResizable = other._isResizable;
		_sharedBaseStorage = SharedRef<IStorage>.CreateCopy(ref other._sharedBaseStorage);
	}

	/// <summary>
	/// Creates a <see cref="T:LibHac.Fs.SubStorage" /> from a subsection of another <see cref="T:LibHac.Fs.IStorage" />.
	/// <paramref name="baseStorage" /> will not be disposed when the created <see cref="T:LibHac.Fs.SubStorage" /> is disposed.
	/// </summary>
	/// <param name="baseStorage">The base <see cref="T:LibHac.Fs.IStorage" />. Caller retains ownership.</param>
	/// <param name="offset">The offset in the base storage at which to begin the created SubStorage.</param>
	/// <param name="size">The size of the created SubStorage.</param>
	public SubStorage(IStorage baseStorage, long offset, long size)
	{
		BaseStorage = baseStorage;
		_offset = offset;
		_size = size;
		_isResizable = false;
	}

	/// <summary>
	/// Creates a <see cref="T:LibHac.Fs.SubStorage" /> from a subsection of another <see cref="T:LibHac.Fs.SubStorage" />.
	/// <paramref name="other" /> will not be disposed when the created <see cref="T:LibHac.Fs.SubStorage" /> is disposed.
	/// Any shared references to the base <see cref="T:LibHac.Fs.IStorage" /> will be copied over.
	/// </summary>
	/// <remarks>
	/// The created SubStorage will directly use the base <see cref="T:LibHac.Fs.IStorage" /> of <paramref name="other" />
	/// and will adjust the <paramref name="offset" /> and <paramref name="size" /> accordingly.
	/// This avoids the overhead of going through two SubStorage layers.
	/// </remarks>
	/// <param name="other">The base SubStorage.</param>
	/// <param name="offset">The offset in the base storage at which to begin the created SubStorage.</param>
	/// <param name="size">The size of the SubStorage.</param>
	public SubStorage(SubStorage other, long offset, long size)
	{
		BaseStorage = other.BaseStorage;
		_offset = other._offset + offset;
		_size = size;
		_isResizable = false;
		_sharedBaseStorage = SharedRef<IStorage>.CreateCopy(ref other._sharedBaseStorage);
	}

	/// <summary>
	/// Creates a <see cref="T:LibHac.Fs.SubStorage" /> from a subsection of another <see cref="T:LibHac.Fs.IStorage" />.
	/// Holds a reference to <paramref name="baseStorage" /> until disposed.
	/// </summary>
	/// <param name="baseStorage">The base <see cref="T:LibHac.Fs.IStorage" />.</param>
	/// <param name="offset">The offset in the base storage at which to begin the created SubStorage.</param>
	/// <param name="size">The size of the created SubStorage.</param>
	public SubStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long offset, long size)
	{
		BaseStorage = baseStorage.Get;
		_offset = offset;
		_size = size;
		_isResizable = false;
		_sharedBaseStorage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
	}

	public override void Dispose()
	{
		_sharedBaseStorage.Destroy();
		base.Dispose();
	}

	/// <summary>
	/// Sets this <see cref="T:LibHac.Fs.SubStorage" /> to be a copy of <paramref name="other" />.
	/// Any shared references in <paramref name="other" /> will be copied.
	/// </summary>
	/// <param name="other">The <see cref="T:LibHac.Fs.SubStorage" /> used to initialize this one.</param>
	public void Set(SubStorage other)
	{
		if (this != other)
		{
			BaseStorage = other.BaseStorage;
			_offset = other._offset;
			_size = other._size;
			_isResizable = other._isResizable;
			_sharedBaseStorage.SetByCopy(ref other._sharedBaseStorage);
		}
	}

	private bool IsValid()
	{
		return BaseStorage != null;
	}

	/// <summary>
	/// Sets whether the <see cref="T:LibHac.Fs.SubStorage" /> is resizable or not.
	/// </summary>
	/// <param name="isResizable"><see langword="true" /> if the <see cref="T:LibHac.Fs.SubStorage" /> should
	/// be resizable. <see langword="false" /> if not.</param>
	public void SetResizable(bool isResizable)
	{
		_isResizable = isResizable;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		Result result = IStorage.CheckAccessRange(offset, destination.Length, _size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = BaseStorage.Read(_offset + offset, destination);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		if (source.Length == 0)
		{
			return Result.Success;
		}
		Result result = IStorage.CheckAccessRange(offset, source.Length, _size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = BaseStorage.Write(_offset + offset, source);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		Result result = BaseStorage.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		if (!_isResizable)
		{
			return ResultFs.UnsupportedSetSizeForNotResizableSubStorage.Log();
		}
		Result result = IStorage.CheckOffsetAndSize(_offset, size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = BaseStorage.GetSize(out var size2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (size2 != _offset + _size)
		{
			return ResultFs.UnsupportedSetSizeForResizableSubStorage.Log();
		}
		result = BaseStorage.SetSize(_offset + size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_size = size;
		return Result.Success;
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		size = _size;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		if (operationId != OperationId.InvalidateCache)
		{
			if (size == 0L)
			{
				return Result.Success;
			}
			Result result = IStorage.CheckOffsetAndSize(_offset, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return BaseStorage.OperateRange(outBuffer, operationId, _offset + offset, size, inBuffer);
	}
}
