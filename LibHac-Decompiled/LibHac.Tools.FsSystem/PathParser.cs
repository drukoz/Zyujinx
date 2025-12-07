using System;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem;

/// <summary>
/// Enumerates a file or directory path one segment at a time.
/// </summary>
/// <remarks>When the parser is initialized <see cref="M:LibHac.Tools.FsSystem.PathParser.GetCurrent" />
/// will return the root directory name, i.e. an empty string.</remarks>
[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public ref struct PathParser
{
	private global::System.ReadOnlySpan<byte> _path;

	private int _offset;

	private int _length;

	private bool _finished;

	public unsafe PathParser(global::System.ReadOnlySpan<byte> path)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		if (path.Length < 1 || *(byte*)path[0] != 47)
		{
			throw new ArgumentException("Path must begin with a '/'");
		}
		_path = path;
		_offset = 0;
		_length = 0;
		_finished = path.Length == 1 || *(byte*)path[1] == 0;
	}

	/// <summary>
	/// Moves the iterator to the next segment in the path and gets the name of that segment.
	/// </summary>
	/// <param name="name">When this method returns, contains the path segment's name.</param>
	/// <returns><see langword="true" /> if the <see cref="T:LibHac.Tools.FsSystem.PathParser" /> was able to
	/// move to the next path segment.
	/// <see langword="false" /> if there are no remaining path segments.</returns>
	public bool TryGetNext(out global::System.ReadOnlySpan<byte> name)
	{
		bool result = MoveNext();
		name = GetCurrent();
		return result;
	}

	/// <summary>
	/// Moves the iterator to the next segment in the path.
	/// </summary>
	/// <returns><see langword="true" /> if the <see cref="T:LibHac.Tools.FsSystem.PathParser" /> was able to
	/// move to the next path segment.
	/// <see langword="false" /> if there are no remaining path segments.</returns>
	public unsafe bool MoveNext()
	{
		if (_finished)
		{
			return false;
		}
		_offset = _offset + _length + 1;
		int i;
		for (i = _offset; i < _path.Length && *(bool*)_path[i] && *(byte*)_path[i] != 47; i++)
		{
		}
		_finished = i + 1 >= _path.Length || *(byte*)_path[i] == 0;
		_length = i - _offset;
		return true;
	}

	/// <summary>
	/// Gets the current path segment's name.
	/// </summary>
	/// <returns>The current path segment.</returns>
	public global::System.ReadOnlySpan<byte> GetCurrent()
	{
		return _path.Slice(_offset, _length);
	}

	/// <summary>
	/// Checks if the current path segment is the final one.
	/// </summary>
	/// <returns><see langword="true" /> if the current path segment is the final one.</returns>
	public bool IsFinished()
	{
		return _finished;
	}
}
