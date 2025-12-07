using System;
using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Fs;

/// <summary>
/// Represents a file path stored as a UTF-8 string.
/// </summary>
/// <remarks>
/// <para>A <see cref="T:LibHac.Fs.Path" /> has three parts to it:<br />
/// 1. A <see cref="T:System.Byte" /> <see cref="T:System.ReadOnlySpan`1" /> that points to the current path string.<br />
/// 2. A write buffer that can be allocated if operations need to be done on the path.<br />
/// 3. An <c>IsNormalized</c> flag that tracks the path normalization status of the current path.</para>
/// <para>There are two different ways to initialize a <see cref="T:LibHac.Fs.Path" />. The "Initialize*" methods will
/// ensure a write buffer is allocated and copy the input path to it. <see cref="M:LibHac.Fs.Path.SetShallowBuffer(System.ReadOnlySpan{System.Byte})" /> will
/// directly use the input buffer without copying. If this method is used, the caller must ensure the path
/// is normalized before passing it to <see cref="M:LibHac.Fs.Path.SetShallowBuffer(System.ReadOnlySpan{System.Byte})" />.</para>
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para></remarks>
[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[DebuggerDisplay("{ToString(),nq}")]
[NonCopyableDisposable]
public ref struct Path
{
	/// <summary>
	/// Used to store a path in a non-ref struct.
	/// </summary>
	[DebuggerDisplay("{ToString(),nq}")]
	public struct Stored : global::System.IDisposable
	{
		private static readonly byte[] EmptyBuffer = new byte[1];

		private byte[] _buffer;

		private int _length;

		public Stored()
		{
			_buffer = EmptyBuffer;
			_length = 0;
		}

		public void Dispose()
		{
			byte[] array = Shared.Move(ref _buffer);
			if (array != null)
			{
				ArrayPool<byte>.Shared.Return(array, false);
			}
		}

		/// <summary>
		/// Initializes this <see cref="T:LibHac.Fs.Path.Stored" /> path with the data from a standard <see cref="T:LibHac.Fs.Path" />.
		/// <paramref name="path" /> must be normalized.
		/// </summary>
		/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> used to initialize this one.</param>
		/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
		/// <see cref="P:LibHac.Fs.ResultFs.NotNormalized" />: The <c>IsNormalized</c> flag of
		/// <paramref name="path" /> is not <see langword="true" />.</returns>
		public Result Initialize([In][ScopedRef][RequiresLocation] ref Path path)
		{
			if (!path._isNormalized)
			{
				return ResultFs.NotNormalized.Log();
			}
			_length = path.GetLength();
			Result result = Preallocate(_length + 1);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (StringUtils.Copy(global::System.Span<byte>.op_Implicit(_buffer), path._string, _length + 1) != _length)
			{
				return ResultFs.UnexpectedInPathA.Log();
			}
			return Result.Success;
		}

		public Result InitializeAsEmpty()
		{
			_buffer = EmptyBuffer;
			_length = 0;
			return Result.Success;
		}

		public readonly int GetLength()
		{
			return _length;
		}

		public readonly global::System.ReadOnlySpan<byte> GetString()
		{
			return global::System.ReadOnlySpan<byte>.op_Implicit(_buffer);
		}

		/// <summary>
		/// Creates a <see cref="T:LibHac.Fs.Path" /> from this <see cref="T:LibHac.Fs.Path.Stored" />. This <see cref="T:LibHac.Fs.Path.Stored" />
		/// must not be reinitialized or disposed for the lifetime of the created <see cref="T:LibHac.Fs.Path" />.
		/// </summary>
		/// <returns>The created <see cref="T:LibHac.Fs.Path" />.</returns>
		public readonly Path DangerousGetPath()
		{
			Path result = new Path();
			result._string = global::System.ReadOnlySpan<byte>.op_Implicit(_buffer);
			result._isNormalized = true;
			return result;
		}

		private Result Preallocate(int length)
		{
			if (_buffer != null && _buffer.Length > length)
			{
				return Result.Success;
			}
			int num = Alignment.AlignUp<int>(length, 8uL);
			byte[] buffer = ArrayPool<byte>.Shared.Rent(num);
			byte[] buffer2 = _buffer;
			_buffer = buffer;
			if (buffer2 != null && buffer2.Length > 1)
			{
				ArrayPool<byte>.Shared.Return(buffer2, false);
			}
			return Result.Success;
		}

		public string ToString()
		{
			return StringUtils.Utf8ZToString(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
		}
	}

	private const int SeparatorLength = 1;

	private const int NullTerminatorLength = 1;

	private const int WriteBufferAlignmentLength = 8;

	private global::System.ReadOnlySpan<byte> _string;

	private byte[] _writeBuffer;

	private int _writeBufferLength;

	private bool _isNormalized;

	private static global::System.ReadOnlySpan<byte> EmptyPath => (global::System.ReadOnlySpan<byte>)new byte[1] { 0 };

	public Path()
	{
		_string = EmptyPath;
		_writeBuffer = null;
		_writeBufferLength = 0;
		_isNormalized = false;
	}

	public void Dispose()
	{
		byte[] array = Shared.Move(ref _writeBuffer);
		if (array != null)
		{
			ArrayPool<byte>.Shared.Return(array, false);
		}
	}

	/// <summary>
	/// Gets the current write buffer.
	/// </summary>
	/// <returns>The write buffer.</returns>
	internal global::System.Span<byte> GetWriteBuffer()
	{
		return MemoryExtensions.AsSpan<byte>(_writeBuffer);
	}

	/// <summary>
	/// Gets the current length of the write buffer.
	/// </summary>
	/// <returns>The write buffer length.</returns>
	internal readonly long GetWriteBufferLength()
	{
		return _writeBufferLength;
	}

	/// <summary>
	/// Calculates the length of the current string.
	/// </summary>
	/// <returns>The length of the current string&gt;</returns>
	public readonly int GetLength()
	{
		return StringUtils.GetLength(GetString());
	}

	/// <summary>
	/// Returns <see langword="true" /> if the <see cref="T:LibHac.Fs.Path" /> has no buffer or has an empty string.
	/// </summary>
	/// <returns><see langword="true" /> if the current path is empty; otherwise <see langword="false" />.</returns>
	public readonly bool IsEmpty()
	{
		return _string.At(0) == 0;
	}

	/// <summary>
	/// Calculates if the first "<paramref name="length" />" characters of the
	/// current path and <paramref name="value" /> are the same.
	/// </summary>
	/// <param name="value">The string to compare to this <see cref="T:LibHac.Fs.Path" />.</param>
	/// <param name="length">The maximum number of characters to compare.</param>
	/// <returns><see langword="true" /> if the strings are the same; otherwise <see langword="false" />.</returns>
	public readonly bool IsMatchHead([ScopedRef] global::System.ReadOnlySpan<byte> value, int length)
	{
		return StringUtils.Compare(GetString(), value, length) == 0;
	}

	public static bool operator !=([ScopedRef] in Path left, [ScopedRef] in Path right)
	{
		return !(left == right);
	}

	public static bool operator !=([ScopedRef] in Path left, [ScopedRef] global::System.ReadOnlySpan<byte> right)
	{
		return !(left == right);
	}

	public static bool operator ==(in Path left, in Path right)
	{
		return StringUtils.Compare(left.GetString(), right.GetString()) == 0;
	}

	public static bool operator ==(in Path left, global::System.ReadOnlySpan<byte> right)
	{
		return StringUtils.Compare(left.GetString(), right) == 0;
	}

	/// <summary>
	/// Releases this <see cref="T:LibHac.Fs.Path" />'s write buffer and returns it to the caller.
	/// </summary>
	/// <returns>The write buffer if the <see cref="T:LibHac.Fs.Path" /> had one; otherwise <see langword="null" />.</returns>
	public byte[] ReleaseBuffer()
	{
		_string = EmptyPath;
		_writeBufferLength = 0;
		return Shared.Move(ref _writeBuffer);
	}

	/// <summary>
	/// Releases any current write buffer and sets this <see cref="T:LibHac.Fs.Path" /> to an empty string.
	/// </summary>
	private void ClearBuffer()
	{
		byte[] array = Shared.Move(ref _writeBuffer);
		if (array != null)
		{
			ArrayPool<byte>.Shared.Return(array, false);
		}
		_writeBufferLength = 0;
		_string = EmptyPath;
	}

	/// <summary>
	/// Releases any current write buffer and sets the provided buffer as the new write buffer.
	/// </summary>
	/// <param name="buffer">The new write buffer.</param>
	/// <param name="length">The length of the write buffer.
	/// Must be a multiple of <see cref="F:LibHac.Fs.Path.WriteBufferAlignmentLength" />.</param>
	private void SetModifiableBuffer(byte[] buffer, int length)
	{
		byte[] writeBuffer = _writeBuffer;
		_writeBuffer = buffer;
		if (writeBuffer != null)
		{
			ArrayPool<byte>.Shared.Return(writeBuffer, false);
		}
		_writeBufferLength = length;
		_string = global::System.ReadOnlySpan<byte>.op_Implicit(buffer);
	}

	/// <summary>
	/// Releases any current write buffer and sets <paramref name="buffer" /> as this <see cref="T:LibHac.Fs.Path" />'s string.
	/// </summary>
	/// <param name="buffer">The buffer containing the new path.</param>
	private void SetReadOnlyBuffer(global::System.ReadOnlySpan<byte> buffer)
	{
		_string = buffer;
		byte[] array = Shared.Move(ref _writeBuffer);
		if (array != null)
		{
			ArrayPool<byte>.Shared.Return(array, false);
		}
		_writeBufferLength = 0;
	}

	/// <summary>
	/// Ensures the write buffer is the specified <paramref name="length" /> or larger.
	/// </summary>
	/// <param name="length">The minimum desired length.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	private Result Preallocate(int length)
	{
		if (_writeBufferLength > length)
		{
			return Result.Success;
		}
		int num = Alignment.AlignUp<int>(length, 8uL);
		byte[] buffer = ArrayPool<byte>.Shared.Rent(num);
		SetModifiableBuffer(buffer, num);
		return Result.Success;
	}

	/// <summary>
	/// Releases any current write buffer and sets <paramref name="buffer" /> as this <see cref="T:LibHac.Fs.Path" />'s string.<br />
	/// The path contained by <paramref name="buffer" /> must be normalized.
	/// </summary>
	/// <remarks>It is up to the caller to ensure the path contained by <paramref name="buffer" /> is normalized.
	/// This function will always set the <c>IsNormalized</c> flag to <see langword="true" />.</remarks>
	/// <param name="buffer">The buffer containing the new path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result SetShallowBuffer(global::System.ReadOnlySpan<byte> buffer)
	{
		SetReadOnlyBuffer(buffer);
		_isNormalized = true;
		return Result.Success;
	}

	/// <summary>
	/// Gets the buffer containing the current path. 
	/// </summary>
	/// <remarks>This <see cref="T:LibHac.Fs.Path" />'s <c>IsNormalized</c> flag should be
	/// <see langword="true" /> before calling this function.</remarks>
	/// <returns>The buffer containing the current path.</returns>
	public readonly global::System.ReadOnlySpan<byte> GetString()
	{
		return _string;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> with the data from another Path.<br />
	/// <paramref name="other" /> must be normalized.
	/// </summary>
	/// <remarks>This <see cref="T:LibHac.Fs.Path" />'s <c>IsNormalized</c> flag will be set to
	/// the value of <paramref name="other" />'s flag.</remarks>
	/// <param name="other">The <see cref="T:LibHac.Fs.Path" /> used to initialize this one.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.NotNormalized" />: The <c>IsNormalized</c> flag of
	/// <paramref name="other" /> is not <see langword="true" />.</returns>
	public Result Initialize([In][ScopedRef][RequiresLocation] ref Path other)
	{
		if (!other._isNormalized)
		{
			return ResultFs.NotNormalized.Log();
		}
		int length = other.GetLength();
		Result result = Preallocate(length + 1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (StringUtils.Copy(global::System.Span<byte>.op_Implicit(_writeBuffer), other.GetString(), length + 1) != length)
		{
			return ResultFs.UnexpectedInPathA.Log();
		}
		_isNormalized = other._isNormalized;
		return Result.Success;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> with the data from a <see cref="T:LibHac.Fs.Path.Stored" /> path.
	/// </summary>
	/// <remarks>Ensures we have a large enough write buffer and copies the path to it.
	/// This function always sets the <c>IsNormalized</c> flag to <see langword="true" />
	/// because <see cref="T:LibHac.Fs.Path.Stored" /> paths are always normalized upon initialization.</remarks>
	/// <param name="other">The <see cref="T:LibHac.Fs.Path.Stored" /> path used to initialize this <see cref="T:LibHac.Fs.Path" />.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result Initialize([In][ScopedRef][RequiresLocation] ref Stored other)
	{
		int length = other.GetLength();
		Result result = Preallocate(length + 1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (StringUtils.Copy(global::System.Span<byte>.op_Implicit(_writeBuffer), other.GetString(), length + 1) != length)
		{
			return ResultFs.UnexpectedInPathA.Log();
		}
		_isNormalized = true;
		return Result.Success;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> using the path in the provided buffer.
	/// </summary>
	/// <remarks>Ensures the write buffer is large enough to hold <paramref name="path" />
	/// and copies <paramref name="path" /> to the write buffer.<br />
	/// This function does not modify the <c>IsNormalized</c> flag.</remarks>
	/// <param name="path">The buffer containing the path to use.</param>
	/// <param name="length">The length of the provided path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	private Result InitializeImpl([ScopedRef] global::System.ReadOnlySpan<byte> path, int length)
	{
		if (length == 0 || path.At(0) == 0)
		{
			ClearBuffer();
			return Result.Success;
		}
		Result result = Preallocate(length + 1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (StringUtils.Copy(GetWriteBuffer(), path, length + 1) < length)
		{
			return ResultFs.UnexpectedInPathA.Log();
		}
		return Result.Success;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> using the path in the provided buffer.
	/// </summary>
	/// <remarks>Ensures the write buffer is large enough to hold <paramref name="path" />
	/// and copies <paramref name="path" /> to the write buffer.<br />
	/// This function will always set the <c>IsNormalized</c> flag to <see langword="false" />.</remarks>
	/// <param name="path">The buffer containing the path to use.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result Initialize([ScopedRef] global::System.ReadOnlySpan<byte> path)
	{
		Result result = InitializeImpl(path, StringUtils.GetLength(path));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_isNormalized = false;
		return Result.Success;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> using the path in the provided buffer and
	/// normalizes it if the path is a relative path or a Windows path.
	/// </summary>
	/// <remarks>This function normalizes relative paths and Windows paths but does not normalize any other paths,
	/// although all paths are checked for invalid characters and if the path is in a valid format.<br />
	/// The <c>IsNormalized</c> flag will always be set to <see langword="true" /> even if the incoming path
	/// is not normalized. This can lead to a situation where the path is not normalized yet the
	/// <c>IsNormalized</c> flag is still <see langword="true" />.</remarks>
	/// <param name="path">The buffer containing the path to use.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidCharacter" />: The path contains an invalid character.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidPathFormat" />: The path is not in a valid format.</returns>
	public Result InitializeWithNormalization(global::System.ReadOnlySpan<byte> path)
	{
		Result result = Initialize(path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (_string.At(0) != 0 && !WindowsPath.IsWindowsPath(_string, allowForwardSlashForUnc: false) && _string.At(0) != 47)
		{
			PathFlags flags = default(PathFlags);
			flags.AllowRelativePath();
			result = Normalize(flags);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else if (WindowsPath.IsWindowsPath(_string, allowForwardSlashForUnc: true))
		{
			PathFlags flags2 = default(PathFlags);
			flags2.AllowWindowsPath();
			result = Normalize(flags2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else
		{
			result = PathNormalizer.IsNormalized(out _isNormalized, out var _, _string);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		_isNormalized = true;
		return Result.Success;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> using the path in the provided buffer.
	/// </summary>
	/// <remarks>Ensures the write buffer is large enough to hold <paramref name="path" />
	/// and copies <paramref name="path" /> to the write buffer.<br />
	/// This function will always set the <c>IsNormalized</c> flag to <see langword="false" />.</remarks>
	/// <param name="path">The buffer containing the path to use.</param>
	/// <param name="length">The length of the provided path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result Initialize(global::System.ReadOnlySpan<byte> path, int length)
	{
		Result result = InitializeImpl(path, length);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_isNormalized = false;
		return Result.Success;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> using the path in the provided buffer and
	/// normalizes it if the path is a relative path or a Windows path.
	/// </summary>
	/// <remarks>This function normalizes relative paths and Windows paths but does not normalize any other paths,
	/// although all paths are checked for invalid characters and if the path is in a valid format.<br />
	/// The <c>IsNormalized</c> flag will always be set to <see langword="true" /> even if the incoming path
	/// is not normalized. This can lead to a situation where the path is not normalized yet the
	/// <c>IsNormalized</c> flag is still <see langword="true" />.</remarks>
	/// <param name="path">The buffer containing the path to use.</param>
	/// <param name="length">The length of the provided path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidCharacter" />: The path contains an invalid character.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidPathFormat" />: The path is not in a valid format.</returns>
	public Result InitializeWithNormalization(global::System.ReadOnlySpan<byte> path, int length)
	{
		Result result = Initialize(path, length);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (_string.At(0) != 0 && !WindowsPath.IsWindowsPath(_string, allowForwardSlashForUnc: false) && _string.At(0) != 47)
		{
			PathFlags flags = default(PathFlags);
			flags.AllowRelativePath();
			result = Normalize(flags);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else if (WindowsPath.IsWindowsPath(_string, allowForwardSlashForUnc: true))
		{
			PathFlags flags2 = default(PathFlags);
			flags2.AllowWindowsPath();
			result = Normalize(flags2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else
		{
			result = PathNormalizer.IsNormalized(out _isNormalized, out var _, _string);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		_isNormalized = true;
		return Result.Success;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> using the path in the provided buffer and
	/// replaces any backslashes in the path with forward slashes.
	/// </summary>
	/// <remarks>This function will always set the <c>IsNormalized</c> flag to <see langword="false" />.</remarks>
	/// <param name="path">The buffer containing the path to use.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result InitializeWithReplaceBackslash(global::System.ReadOnlySpan<byte> path)
	{
		Result result = InitializeImpl(path, StringUtils.GetLength(path));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (_writeBufferLength > 1)
		{
			PathUtility.Replace(GetWriteBuffer().Slice(0, _writeBufferLength - 1), 92, 47);
		}
		_isNormalized = false;
		return Result.Success;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> using the path in the provided buffer. If the path begins with two
	/// forward slashes (<c>//</c>), those two forward slashes will be replaced with two backslashes (<c>\\</c>).
	/// </summary>
	/// <remarks>This function will always set the <c>IsNormalized</c> flag to <see langword="false" />.</remarks>
	/// <param name="path">The buffer containing the path to use.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result InitializeWithReplaceForwardSlashes(global::System.ReadOnlySpan<byte> path)
	{
		Result result = InitializeImpl(path, StringUtils.GetLength(path));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (_writeBufferLength > 1)
		{
			global::System.Span<byte> writeBuffer = GetWriteBuffer();
			if (writeBuffer[0] == 47 && writeBuffer[1] == 47)
			{
				writeBuffer[0] = 92;
				writeBuffer[1] = 92;
			}
		}
		_isNormalized = false;
		return Result.Success;
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.Path" /> using the path in the provided buffer
	/// and makes various UNC path-related replacements.
	/// </summary>
	/// <remarks>The following replacements are made:<br />
	/// <c>:///</c> located anywhere in the path is replaced with <c>:/\\</c><br />
	/// <c>@Host://</c> located at the beginning of the path is replaced with <c>@Host:\\</c><br />
	/// <c>//</c> located at the beginning of the path is replaced with <c>\\</c>
	/// <para>This function does not modify the <c>IsNormalized</c> flag.</para>
	/// </remarks>
	/// <param name="path">The buffer containing the path to use.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result InitializeWithReplaceUnc([ScopedRef] global::System.ReadOnlySpan<byte> path)
	{
		Result result = InitializeImpl(path, StringUtils.GetLength(path));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_isNormalized = false;
		if (path.At(0) == 0)
		{
			return Result.Success;
		}
		global::System.Span<byte> span = GetWriteBuffer();
		int num = StringUtils.Find(needle: (global::System.ReadOnlySpan<byte>)new byte[4] { 58, 47, 47, 47 }, haystack: global::System.Span<byte>.op_Implicit(span));
		if (num >= 0)
		{
			span[num + 2] = 92;
			span[num + 3] = 92;
		}
		if (StringUtils.Compare(s2: (global::System.ReadOnlySpan<byte>)new byte[8] { 64, 72, 111, 115, 116, 58, 47, 47 }, s1: global::System.Span<byte>.op_Implicit(span), maxLen: 8) == 0)
		{
			span[6] = 92;
			span[7] = 92;
		}
		if (span.At(0) == 47 && span.At(1) == 47)
		{
			span[0] = 92;
			span[1] = 92;
		}
		return Result.Success;
	}

	/// <summary>
	/// Initializes the <see cref="T:LibHac.Fs.Path" /> as an empty string.
	/// </summary>
	/// <remarks>This function will always set the <c>IsNormalized</c> flag to <see langword="true" />.</remarks>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result InitializeAsEmpty()
	{
		ClearBuffer();
		_isNormalized = true;
		return Result.Success;
	}

	/// <summary>
	/// Updates this <see cref="T:LibHac.Fs.Path" /> by prepending <paramref name="parent" /> to the current path.
	/// </summary>
	/// <remarks>This function does not modify the <c>IsNormalized</c> flag.
	/// If <paramref name="parent" /> is not normalized, this can lead to a situation where the resulting
	/// path is not normalized yet the <c>IsNormalized</c> flag is still <see langword="true" />.</remarks>
	/// <param name="parent">The buffer containing the path to insert.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.NotImplemented" />: The path provided in <paramref name="parent" /> is a Windows path.</returns>
	public unsafe Result InsertParent([ScopedRef] global::System.ReadOnlySpan<byte> parent)
	{
		if (parent.Length == 0 || *(byte*)parent[0] == 0)
		{
			return Result.Success;
		}
		if (WindowsPath.IsWindowsPath(_string, allowForwardSlashForUnc: false))
		{
			return ResultFs.NotImplemented.Log();
		}
		bool flag = false;
		int num = StringUtils.GetLength(parent);
		if (*(byte*)parent[num - 1] == 47 || *(byte*)parent[num - 1] == 92)
		{
			num--;
			flag = true;
		}
		bool flag2 = false;
		global::System.ReadOnlySpan<byte> s = _string;
		if (s.Length != 0 && *(byte*)s[0] == 47)
		{
			s = s.Slice(1);
			flag2 = true;
		}
		int length = StringUtils.GetLength(s);
		byte[] array = null;
		try
		{
			if (_writeBuffer != null)
			{
				array = Shared.Move(ref _writeBuffer);
				ClearBuffer();
			}
			Result result = Preallocate(num + 47 + length + 1);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			global::System.Span<byte> writeBuffer = GetWriteBuffer();
			int num2 = (flag2 ? 1 : 0);
			if (length > 0)
			{
				if (array != null)
				{
					StringUtils.Copy(writeBuffer.Slice(num + 1), global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(array, num2)), length + 1);
				}
				else
				{
					global::System.Span<byte> span = writeBuffer.Slice(num2);
					for (int num3 = length; num3 > 0; num3--)
					{
						span[num3 - 1 + num] = span[num3 - 1];
					}
					span[length + num] = 0;
				}
			}
			int num4 = StringUtils.Copy(writeBuffer, parent, num + 1);
			if (!flag)
			{
				if (num4 != num)
				{
					return ResultFs.UnexpectedInPathA.Log();
				}
			}
			else if (num4 != num + 1)
			{
				return ResultFs.UnexpectedInPathA.Log();
			}
			if (length > 0)
			{
				writeBuffer[num] = 47;
			}
			return Result.Success;
		}
		finally
		{
			if (array != null)
			{
				ArrayPool<byte>.Shared.Return(array, false);
			}
		}
	}

	/// <summary>
	/// Updates this <see cref="T:LibHac.Fs.Path" /> by prepending <paramref name="parent" /> to the current path.
	/// </summary>
	/// <remarks>This function does not modify the <c>IsNormalized</c> flag.
	/// If <paramref name="parent" /> is not normalized, this can lead to a situation where the resulting
	/// path is not normalized yet the <c>IsNormalized</c> flag is still <see langword="true" />.</remarks>
	/// <param name="parent">The <see cref="T:LibHac.Fs.Path" /> to insert.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.NotImplemented" />: The path provided in <paramref name="parent" /> is a Windows path.</returns>
	public Result InsertParent([In][ScopedRef][RequiresLocation] ref Path parent)
	{
		return InsertParent(parent.GetString());
	}

	/// <summary>
	/// Updates this <see cref="T:LibHac.Fs.Path" /> by appending <paramref name="child" /> to the current path.
	/// </summary>
	/// <remarks>This function does not modify the <c>IsNormalized</c> flag.
	/// If <paramref name="child" /> is not normalized, this can lead to a situation where the resulting
	/// path is not normalized yet the <c>IsNormalized</c> flag is still <see langword="true" />.</remarks>
	/// <param name="child">The buffer containing the child path to append to the current path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public unsafe Result AppendChild([ScopedRef] global::System.ReadOnlySpan<byte> child)
	{
		global::System.ReadOnlySpan<byte> span = child;
		if (_string.At(0) != 0)
		{
			if (span.Length != 0 && *(byte*)span[0] == 47)
			{
				span = span.Slice(1);
			}
			if (span.At(0) == 0)
			{
				return Result.Success;
			}
		}
		int num = StringUtils.GetLength(_string);
		if (num == 0)
		{
			return Initialize(child);
		}
		if (*(byte*)_string[num - 1] == 47 || *(byte*)_string[num - 1] == 92)
		{
			num--;
		}
		int length = StringUtils.GetLength(span);
		byte[] array = null;
		try
		{
			if (_writeBuffer != null)
			{
				array = Shared.Move(ref _writeBuffer);
				ClearBuffer();
			}
			Result result = Preallocate(num + 1 + length + 1);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			global::System.Span<byte> writeBuffer = GetWriteBuffer();
			if (array != null && num != 0)
			{
				StringUtils.Copy(writeBuffer, global::System.ReadOnlySpan<byte>.op_Implicit(array), num + 1);
			}
			writeBuffer[num] = 47;
			if (StringUtils.Copy(writeBuffer.Slice(num + 1), span, length + 1) != length)
			{
				return ResultFs.UnexpectedInPathA.Log();
			}
			return Result.Success;
		}
		finally
		{
			if (array != null)
			{
				ArrayPool<byte>.Shared.Return(array, false);
			}
		}
	}

	/// <summary>
	/// Updates this <see cref="T:LibHac.Fs.Path" /> by appending <paramref name="child" /> to the current path.
	/// </summary>
	/// <remarks>This function does not modify the <c>IsNormalized</c> flag.
	/// If <paramref name="child" /> is not normalized, this can lead to a situation where the resulting
	/// path is not normalized yet the <c>IsNormalized</c> flag is still <see langword="true" />.</remarks>
	/// <param name="child">The child <see cref="T:LibHac.Fs.Path" /> to append to the current path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result AppendChild([In][ScopedRef][RequiresLocation] ref Path child)
	{
		return AppendChild(child.GetString());
	}

	/// <summary>
	/// Combines 2 <see cref="T:LibHac.Fs.Path" />s into a single path.
	/// </summary>
	/// <remarks>If <paramref name="path1" /> is empty, this <see cref="T:LibHac.Fs.Path" />'s <c>IsNormalized</c> flag will
	/// be set to the value of <paramref name="path2" />'s flag.
	/// Otherwise the flag will be set to the value of <paramref name="path1" />'s flag.</remarks>
	/// <param name="path1">The first path to combine.</param>
	/// <param name="path2">The second path to combine.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.NotNormalized" />: The <c>IsNormalized</c> flag of either
	/// <paramref name="path1" /> or <paramref name="path2" /> is not <see langword="true" />.</returns>
	public Result Combine([In][ScopedRef][RequiresLocation] ref Path path1, [In][ScopedRef][RequiresLocation] ref Path path2)
	{
		int length = path1.GetLength();
		int length2 = path2.GetLength();
		Result result = Preallocate(length + 1 + length2 + 1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = Initialize(ref path1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (IsEmpty())
		{
			result = Initialize(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else
		{
			result = AppendChild(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	/// <summary>
	/// Combines a <see cref="T:LibHac.Fs.Path" /> and a path string into a single path.
	/// </summary>
	/// <remarks>If <paramref name="path1" /> is not empty, this <see cref="T:LibHac.Fs.Path" />'s <c>IsNormalized</c> flag will
	/// be set to the value of <paramref name="path1" />'s flag.
	/// Otherwise the flag will be set to <see langword="false" />.</remarks>
	/// <param name="path1">The first path to combine.</param>
	/// <param name="path2">The second path to combine.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.NotNormalized" />: The <c>IsNormalized</c> flag of
	/// <paramref name="path1" /> is not <see langword="true" />.</returns>
	public Result Combine([In][ScopedRef][RequiresLocation] ref Path path1, [ScopedRef] global::System.ReadOnlySpan<byte> path2)
	{
		int length = path1.GetLength();
		int length2 = StringUtils.GetLength(path2);
		Result result = Preallocate(length + 1 + length2 + 1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = Initialize(ref path1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = AppendChild(path2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Combines a path string and a <see cref="T:LibHac.Fs.Path" /> into a single path.
	/// </summary>
	/// <remarks>This <see cref="T:LibHac.Fs.Path" />'s <c>IsNormalized</c> flag will
	/// always be set to <see langword="false" />.</remarks>
	/// <param name="path1">The first path to combine.</param>
	/// <param name="path2">The second path to combine.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	public Result Combine([ScopedRef] global::System.ReadOnlySpan<byte> path1, [In][ScopedRef][RequiresLocation] ref Path path2)
	{
		int length = StringUtils.GetLength(path1);
		int length2 = path2.GetLength();
		Result result = Preallocate(length + 1 + length2 + 1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = Initialize(path1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = AppendChild(ref path2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Removes the last entry from this <see cref="T:LibHac.Fs.Path" />.
	/// </summary>
	/// <remarks>This function does not modify the <c>IsNormalized</c> flag.</remarks>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.NotImplemented" />: The path before calling this function was
	/// one of "<c>.</c>", "<c>..</c>", "<c>/</c>" or "<c>\</c>".</returns>
	public Result RemoveChild()
	{
		if (_writeBuffer == null)
		{
			int length = StringUtils.GetLength(_string);
			if (length > 0)
			{
				global::System.ReadOnlySpan<byte> @string = _string;
				Result result = Preallocate(length);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				StringUtils.Copy(global::System.Span<byte>.op_Implicit(_writeBuffer), @string, length + 1);
			}
		}
		global::System.Span<byte> writeBuffer = GetWriteBuffer();
		int length2 = StringUtils.GetLength(global::System.Span<byte>.op_Implicit(writeBuffer));
		if (length2 == 1 && writeBuffer[0] == 47)
		{
			return ResultFs.NotImplemented.Log();
		}
		if (length2 == 1 && writeBuffer[0] == 46)
		{
			return ResultFs.NotImplemented.Log();
		}
		int num = length2;
		if (length2 > 0 && (writeBuffer[num - 1] == 47 || writeBuffer[num - 1] == 92))
		{
			num--;
		}
		if (num > 0)
		{
			num--;
			while (num >= 0 && writeBuffer[num] != 0)
			{
				if (writeBuffer[num] == 47 || writeBuffer[num] == 92)
				{
					if (num == 0)
					{
						writeBuffer[1] = 0;
						num = 1;
					}
					else
					{
						writeBuffer[num] = 0;
					}
					break;
				}
				num--;
			}
		}
		if (num <= 0)
		{
			return ResultFs.NotImplemented.Log();
		}
		return Result.Success;
	}

	/// <summary>
	/// Normalizes the current path according to the provided <paramref name="flags" />.
	/// </summary>
	/// <remarks>If this <see cref="T:LibHac.Fs.Path" />'s <c>IsNormalized</c> flag is set, this function does nothing.
	/// The <c>IsNormalized</c> flag will be set if this function returns successfully.</remarks>
	/// <param name="flags">Flags that specify what types of paths are allowed.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidCharacter" />: The path contains an invalid character.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidPathFormat" />: The path is in an invalid format for the specified <paramref name="flags" />.</returns>
	public Result Normalize(PathFlags flags)
	{
		if (_isNormalized)
		{
			return Result.Success;
		}
		Result result = PathFormatter.IsNormalized(out var isNormalized, out var _, _string, flags);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (isNormalized)
		{
			_isNormalized = true;
			return Result.Success;
		}
		int num = _writeBufferLength;
		if (flags.IsRelativePathAllowed() && PathUtility.IsPathRelative(_string))
		{
			num += 2;
		}
		if (flags.IsWindowsPathAllowed() && WindowsPath.IsWindowsPath(_string, allowForwardSlashForUnc: true))
		{
			num++;
		}
		int num2 = Alignment.AlignUp<int>(num, 8uL);
		byte[] value = null;
		try
		{
			value = ArrayPool<byte>.Shared.Rent(num2);
			result = PathFormatter.Normalize(global::System.Span<byte>.op_Implicit(value), global::System.Span<byte>.op_Implicit(GetWriteBuffer()), flags);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SetModifiableBuffer(Shared.Move(ref value), num2);
			_isNormalized = true;
			return Result.Success;
		}
		finally
		{
			if (value != null)
			{
				ArrayPool<byte>.Shared.Return(value, false);
			}
		}
	}

	public readonly string ToString()
	{
		return StringUtils.Utf8ZToString(_string);
	}

	public bool Equals(object obj)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotSupportedException();
	}

	public int GetHashCode()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
