using System;
using System.IO.Enumeration;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public static class PathTools
{
	private enum NormalizeState
	{
		Initial,
		Normal,
		Delimiter,
		Dot,
		DoubleDot,
		MountName,
		MountDelimiter
	}

	private const char DirectorySeparator = '/';

	private const char MountSeparator = ':';

	public static string Normalize(string inPath)
	{
		if (IsNormalized(MemoryExtensions.AsSpan(inPath)))
		{
			return inPath;
		}
		global::System.Span<char> initialBuffer = stackalloc char[512];
		ValueStringBuilder sb = new ValueStringBuilder(initialBuffer);
		int rootLength = 0;
		int num = Math.Min(inPath.Length, 15);
		for (int i = 0; i < num; i++)
		{
			if (inPath[i] == ':')
			{
				rootLength = i + 1;
				break;
			}
			if (IsDirectorySeparator(inPath[i]))
			{
				break;
			}
		}
		string result = (NormalizeInternal(MemoryExtensions.AsSpan(inPath), rootLength, ref sb) ? inPath : ((object)sb).ToString());
		sb.Dispose();
		return result;
	}

	public static Result Normalize(out U8Span normalizedPath, U8Span path)
	{
		if (path.Length == 0)
		{
			normalizedPath = path;
			return Result.Success;
		}
		normalizedPath = new U8Span(Normalize(((object)path).ToString()));
		return Result.Success;
	}

	internal unsafe static bool NormalizeInternal(global::System.ReadOnlySpan<char> path, int rootLength, ref ValueStringBuilder sb)
	{
		if (rootLength > 0)
		{
			sb.Append(path.Slice(0, rootLength));
		}
		bool result = true;
		NormalizeState normalizeState = NormalizeState.Initial;
		for (int i = rootLength; i < path.Length; i++)
		{
			char c = *(char*)path[i];
			switch (normalizeState)
			{
			case NormalizeState.Initial:
				if (IsDirectorySeparator(c))
				{
					normalizeState = NormalizeState.Delimiter;
					sb.Append(c);
				}
				else if (c == '.')
				{
					result = false;
					normalizeState = NormalizeState.Dot;
					sb.Append('/');
					sb.Append(c);
				}
				else
				{
					result = false;
					normalizeState = NormalizeState.Normal;
					sb.Append('/');
					sb.Append(c);
				}
				break;
			case NormalizeState.Normal:
				if (IsDirectorySeparator(c))
				{
					normalizeState = NormalizeState.Delimiter;
					sb.Append(c);
				}
				else
				{
					sb.Append(c);
				}
				break;
			case NormalizeState.Delimiter:
				if (IsDirectorySeparator(c))
				{
					result = false;
				}
				else if (c == '.')
				{
					normalizeState = NormalizeState.Dot;
					sb.Append(c);
				}
				else
				{
					normalizeState = NormalizeState.Normal;
					sb.Append(c);
				}
				break;
			case NormalizeState.Dot:
				if (IsDirectorySeparator(c))
				{
					result = false;
					normalizeState = NormalizeState.Delimiter;
					sb.Length--;
				}
				else if (c == '.')
				{
					normalizeState = NormalizeState.DoubleDot;
					sb.Append(c);
				}
				else
				{
					normalizeState = NormalizeState.Normal;
					sb.Append(c);
				}
				break;
			case NormalizeState.DoubleDot:
				if (IsDirectorySeparator(c))
				{
					result = false;
					normalizeState = NormalizeState.Delimiter;
					int num = sb.Length - 1;
					int num2 = 0;
					while (num > rootLength)
					{
						if (IsDirectorySeparator(sb[num]))
						{
							num2++;
							if (num2 == 2)
							{
								break;
							}
						}
						num--;
					}
					sb.Length = num + 1;
				}
				else
				{
					normalizeState = NormalizeState.Normal;
				}
				break;
			}
		}
		switch (normalizeState)
		{
		case NormalizeState.Dot:
			result = false;
			sb.Length -= 2;
			break;
		case NormalizeState.DoubleDot:
		{
			result = false;
			int num3 = sb.Length - 1;
			int num4 = 0;
			while (num3 > rootLength)
			{
				if (IsDirectorySeparator(sb[num3]))
				{
					num4++;
					if (num4 == 2)
					{
						break;
					}
				}
				num3--;
			}
			sb.Length = num3;
			break;
		}
		}
		if (sb.Length == rootLength)
		{
			sb.Append('/');
			return false;
		}
		return result;
	}

	public static string GetParentDirectory(string path)
	{
		int num = path.Length - 1;
		if (num == 0)
		{
			return string.Empty;
		}
		if (path[num] == '/')
		{
			num--;
		}
		if (num >= 0 && path[num] == ':')
		{
			return string.Empty;
		}
		while (num >= 0 && path[num] != '/')
		{
			num--;
		}
		if (num == 0 || (num > 0 && path[num - 1] == ':'))
		{
			num++;
		}
		return path.Substring(0, num);
	}

	public unsafe static global::System.ReadOnlySpan<byte> GetParentDirectory(global::System.ReadOnlySpan<byte> path)
	{
		int num = StringUtils.GetLength(path) - 1;
		if (*(byte*)path[num] == 47)
		{
			num--;
		}
		while (num >= 1 && *(byte*)path[num] != 47)
		{
			num--;
		}
		num = Math.Max(num, 1);
		return path.Slice(0, num);
	}

	/// <summary>
	/// Returns the name and extension parts of the given path. The returned ReadOnlySpan
	/// contains the characters of the path that follows the last separator in path.
	/// </summary>
	public unsafe static global::System.ReadOnlySpan<byte> GetFileName(global::System.ReadOnlySpan<byte> path)
	{
		int num = path.Length;
		while (num >= 1 && *(byte*)path[num - 1] != 47)
		{
			num--;
		}
		num = Math.Max(num, 0);
		return path.Slice(num, path.Length - num);
	}

	public unsafe static global::System.ReadOnlySpan<byte> GetLastSegment(global::System.ReadOnlySpan<byte> path)
	{
		int length = StringUtils.GetLength(path);
		if (length == 0)
		{
			return path;
		}
		int num = ((*(byte*)path[length - 1] == 47) ? (length - 1) : length);
		int num2 = num;
		while (num2 >= 1 && *(byte*)path[num2 - 1] != 47)
		{
			num2--;
		}
		num2 = Math.Max(num2, 0);
		return path.Slice(num2, num - num2);
	}

	public unsafe static bool IsNormalized(global::System.ReadOnlySpan<char> path)
	{
		NormalizeState normalizeState = NormalizeState.Initial;
		global::System.ReadOnlySpan<char> readOnlySpan = path;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			char c = *(char*)readOnlySpan[i];
			if (c == '\0')
			{
				break;
			}
			switch (normalizeState)
			{
			case NormalizeState.Initial:
				if (c == '/')
				{
					normalizeState = NormalizeState.Delimiter;
					break;
				}
				if (IsValidMountNameChar(c))
				{
					normalizeState = NormalizeState.MountName;
					break;
				}
				return false;
			case NormalizeState.Normal:
				if (c == '/')
				{
					normalizeState = NormalizeState.Delimiter;
				}
				break;
			case NormalizeState.Delimiter:
				switch (c)
				{
				case '/':
					return false;
				case '.':
					normalizeState = NormalizeState.Dot;
					break;
				default:
					normalizeState = NormalizeState.Normal;
					break;
				}
				break;
			case NormalizeState.Dot:
				switch (c)
				{
				case '/':
					return false;
				case '.':
					normalizeState = NormalizeState.DoubleDot;
					break;
				default:
					normalizeState = NormalizeState.Normal;
					break;
				}
				break;
			case NormalizeState.DoubleDot:
				if (c == '/')
				{
					return false;
				}
				normalizeState = NormalizeState.Normal;
				break;
			case NormalizeState.MountName:
				if (!IsValidMountNameChar(c))
				{
					if (c != ':')
					{
						return false;
					}
					normalizeState = NormalizeState.MountDelimiter;
				}
				break;
			case NormalizeState.MountDelimiter:
				if (c == '/')
				{
					normalizeState = NormalizeState.Delimiter;
					break;
				}
				return false;
			}
		}
		if (normalizeState != NormalizeState.Normal)
		{
			return normalizeState == NormalizeState.Delimiter;
		}
		return true;
	}

	public unsafe static bool IsNormalized(global::System.ReadOnlySpan<byte> path)
	{
		NormalizeState normalizeState = NormalizeState.Initial;
		global::System.ReadOnlySpan<byte> readOnlySpan = path;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			byte b = *(byte*)readOnlySpan[i];
			if (b == 0)
			{
				break;
			}
			switch (normalizeState)
			{
			case NormalizeState.Initial:
				if (b == 47)
				{
					normalizeState = NormalizeState.Delimiter;
					break;
				}
				if (IsValidMountNameChar(b))
				{
					normalizeState = NormalizeState.MountName;
					break;
				}
				return false;
			case NormalizeState.Normal:
				if (b == 47)
				{
					normalizeState = NormalizeState.Delimiter;
				}
				break;
			case NormalizeState.Delimiter:
				switch (b)
				{
				case 47:
					return false;
				case 46:
					normalizeState = NormalizeState.Dot;
					break;
				default:
					normalizeState = NormalizeState.Normal;
					break;
				}
				break;
			case NormalizeState.Dot:
				switch (b)
				{
				case 47:
					return false;
				case 46:
					normalizeState = NormalizeState.DoubleDot;
					break;
				default:
					normalizeState = NormalizeState.Normal;
					break;
				}
				break;
			case NormalizeState.DoubleDot:
				if (b == 47)
				{
					return false;
				}
				normalizeState = NormalizeState.Normal;
				break;
			case NormalizeState.MountName:
				if (!IsValidMountNameChar(b))
				{
					if (b != 58)
					{
						return false;
					}
					normalizeState = NormalizeState.MountDelimiter;
				}
				break;
			case NormalizeState.MountDelimiter:
				if (b == 47)
				{
					normalizeState = NormalizeState.Delimiter;
					break;
				}
				return false;
			}
		}
		if (normalizeState != NormalizeState.Normal)
		{
			return normalizeState == NormalizeState.Delimiter;
		}
		return true;
	}

	/// <summary>
	/// Checks if either of the 2 paths is a sub-path of the other. Input paths must be normalized.
	/// </summary>
	/// <param name="path1">The first path to be compared.</param>
	/// <param name="path2">The second path to be compared.</param>
	/// <returns></returns>
	public unsafe static bool IsSubPath(global::System.ReadOnlySpan<char> path1, global::System.ReadOnlySpan<char> path2)
	{
		if (path1.Length == 0 || path2.Length == 0)
		{
			return true;
		}
		if (*(ushort*)path1[path1.Length - 1] == 47)
		{
			path1 = path1.Slice(0, path1.Length - 1);
		}
		if (*(ushort*)path2[path2.Length - 1] == 47)
		{
			path2 = path2.Slice(0, path2.Length - 1);
		}
		global::System.ReadOnlySpan<char> readOnlySpan = ((path1.Length < path2.Length) ? path1 : path2);
		global::System.ReadOnlySpan<char> readOnlySpan2 = ((path1.Length < path2.Length) ? path2 : path1);
		if (!MemoryExtensions.SequenceEqual<char>(readOnlySpan, readOnlySpan2.Slice(0, readOnlySpan.Length)))
		{
			return false;
		}
		if (readOnlySpan2.Length > readOnlySpan.Length + 1)
		{
			return *(ushort*)readOnlySpan2[readOnlySpan.Length] == 47;
		}
		return false;
	}

	/// <summary>
	/// Checks if either of the 2 paths is a sub-path of the other. Input paths must be normalized.
	/// </summary>
	/// <param name="path1">The first path to be compared.</param>
	/// <param name="path2">The second path to be compared.</param>
	/// <returns></returns>
	public unsafe static bool IsSubPath(global::System.ReadOnlySpan<byte> path1, global::System.ReadOnlySpan<byte> path2)
	{
		if (path1.Length == 0 || path2.Length == 0)
		{
			return true;
		}
		if (*(byte*)path1[path1.Length - 1] == 47)
		{
			path1 = path1.Slice(0, path1.Length - 1);
		}
		if (*(byte*)path2[path2.Length - 1] == 47)
		{
			path2 = path2.Slice(0, path2.Length - 1);
		}
		global::System.ReadOnlySpan<byte> readOnlySpan = ((path1.Length < path2.Length) ? path1 : path2);
		global::System.ReadOnlySpan<byte> readOnlySpan2 = ((path1.Length < path2.Length) ? path2 : path1);
		if (!MemoryExtensions.SequenceEqual<byte>(readOnlySpan, readOnlySpan2.Slice(0, readOnlySpan.Length)))
		{
			return false;
		}
		if (readOnlySpan2.Length > readOnlySpan.Length + 1)
		{
			return *(byte*)readOnlySpan2[readOnlySpan.Length] == 47;
		}
		return false;
	}

	public static string Combine(string path1, string path2)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		if (path1 == null || path2 == null)
		{
			throw new NullReferenceException();
		}
		if (string.IsNullOrEmpty(path1))
		{
			return path2;
		}
		if (string.IsNullOrEmpty(path2))
		{
			return path1;
		}
		if (IsDirectorySeparator(path1[path1.Length - 1]) || IsDirectorySeparator(path2[0]))
		{
			return path1 + path2;
		}
		return path1 + "/" + path2;
	}

	[MethodImpl(256)]
	internal static bool IsDirectorySeparator(char c)
	{
		return c == '/';
	}

	[MethodImpl(256)]
	internal static bool IsDirectorySeparator(byte c)
	{
		return c == 47;
	}

	public static Result GetMountName(string path, out string mountName)
	{
		int length;
		Result mountNameLength = GetMountNameLength(path, out length);
		if (mountNameLength.IsFailure())
		{
			UnsafeHelpers.SkipParamInit<string>(out mountName);
			return mountNameLength;
		}
		mountName = path.Substring(0, length);
		return Result.Success;
	}

	public static Result GetMountNameLength(string path, out int length)
	{
		UnsafeHelpers.SkipParamInit<int>(out length);
		int num = Math.Min(path.Length, 15);
		for (int i = 0; i < num; i++)
		{
			if (path[i] == ':')
			{
				length = i;
				return Result.Success;
			}
		}
		return ResultFs.InvalidMountName.Log();
	}

	public static bool MatchesPattern(string searchPattern, string name, bool ignoreCase)
	{
		return FileSystemName.MatchesSimpleExpression(MemoryExtensions.AsSpan(searchPattern), MemoryExtensions.AsSpan(name), ignoreCase);
	}

	private static bool IsValidMountNameChar(char c)
	{
		c = (char)(c | 0x20u);
		if (c >= 'a')
		{
			return c <= 'z';
		}
		return false;
	}

	private static bool IsValidMountNameChar(byte c)
	{
		return IsValidMountNameChar((char)c);
	}
}
