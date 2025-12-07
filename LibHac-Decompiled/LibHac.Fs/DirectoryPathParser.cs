using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Fs;

/// <summary>
/// Iterates through each directory in a path beginning with the root directory.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[NonCopyableDisposable]
public ref struct DirectoryPathParser
{
	private global::System.Span<byte> _buffer;

	private byte _replacedChar;

	private int _position;

	private Path _currentPath;

	public DirectoryPathParser()
	{
		_buffer = global::System.Span<byte>.Empty;
		_replacedChar = 0;
		_position = 0;
		_currentPath = new Path();
	}

	public void Dispose()
	{
		_currentPath.Dispose();
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.DirectoryPathParser" /> with a new <see cref="T:LibHac.Fs.Path" />. The <see cref="T:LibHac.Fs.Path" />
	/// should not be a fixed path that was just initialized with <see cref="M:LibHac.Fs.PathFunctions.SetUpFixedPath(LibHac.Fs.Path@,System.ReadOnlySpan{System.Byte})" />
	/// because we need it to have an allocated write buffer.
	/// </summary>
	/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> to iterate. Must have an allocated write buffer.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result Initialize([ScopedRef] ref Path path)
	{
		global::System.Span<byte> span = ((path.GetWriteBufferLength() != 0L) ? path.GetWriteBuffer() : global::System.Span<byte>.Empty);
		int windowsSkipLength = WindowsPath.GetWindowsSkipLength(global::System.Span<byte>.op_Implicit(span));
		_buffer = span.Slice(windowsSkipLength);
		if (windowsSkipLength != 0)
		{
			Result result = _currentPath.InitializeWithNormalization(global::System.Span<byte>.op_Implicit(span), windowsSkipLength + 1);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_buffer = _buffer.Slice(1);
		}
		else
		{
			global::System.Span<byte> span2 = ReadNextImpl();
			if (!span2.IsEmpty)
			{
				Result result2 = _currentPath.InitializeWithNormalization(global::System.Span<byte>.op_Implicit(span2));
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
			}
		}
		return Result.Success;
	}

	[UnscopedRef]
	public ref readonly Path GetCurrentPath()
	{
		return ref _currentPath;
	}

	public Result ReadNext(out bool isFinished)
	{
		isFinished = false;
		global::System.Span<byte> span = ReadNextImpl();
		if (span.IsEmpty)
		{
			isFinished = true;
			return Result.Success;
		}
		return _currentPath.AppendChild(global::System.Span<byte>.op_Implicit(span));
	}

	private global::System.Span<byte> ReadNextImpl()
	{
		if (_position < 0 || _buffer.At(0) == 0)
		{
			return global::System.Span<byte>.Empty;
		}
		if (_replacedChar != 0)
		{
			_buffer[_position] = _replacedChar;
			if (_replacedChar == 47)
			{
				_position++;
			}
		}
		if (_position == 0 && _buffer.At(0) == 47)
		{
			_replacedChar = _buffer[1];
			_buffer[1] = 0;
			_position = 1;
			return _buffer;
		}
		global::System.Span<byte> result = _buffer.Slice(_position);
		int i;
		for (i = _position; _buffer.At(i) != 47; i++)
		{
			if (_buffer.At(i) == 0)
			{
				if (i == _position)
				{
					result = global::System.Span<byte>.Empty;
				}
				_position = -1;
				return result;
			}
		}
		_replacedChar = 47;
		_buffer[i] = 0;
		_position = i;
		return result;
	}
}
