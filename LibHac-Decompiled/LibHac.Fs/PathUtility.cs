using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Util;

namespace LibHac.Fs;

/// <summary>
/// Contains various utility functions for working with paths.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public static class PathUtility
{
	public static void Replace(global::System.Span<byte> buffer, byte currentChar, byte newChar)
	{
		for (int i = 0; i < buffer.Length; i++)
		{
			if (buffer[i] == currentChar)
			{
				buffer[i] = newChar;
			}
		}
	}

	public unsafe static bool IsCurrentDirectory(global::System.ReadOnlySpan<byte> path)
	{
		if (path.Length < 1)
		{
			return false;
		}
		if (*(byte*)path[0] == 46)
		{
			if (path.Length >= 2 && *(bool*)path[1])
			{
				return *(byte*)path[1] == 47;
			}
			return true;
		}
		return false;
	}

	public unsafe static bool IsParentDirectory(global::System.ReadOnlySpan<byte> path)
	{
		if (path.Length < 2)
		{
			return false;
		}
		if (*(byte*)path[0] == 46 && *(byte*)path[1] == 46)
		{
			if (path.Length >= 3 && *(bool*)path[2])
			{
				return *(byte*)path[2] == 47;
			}
			return true;
		}
		return false;
	}

	public static Result ConvertToFspPath(out FspPath fspPath, global::System.ReadOnlySpan<byte> path)
	{
		UnsafeHelpers.SkipParamInit<FspPath>(out fspPath);
		if (StringUtils.Copy(SpanHelpers.AsByteSpan(ref fspPath), path, 769) >= 769)
		{
			return ResultFs.TooLongPath.Log();
		}
		U8Span value = new U8Span(path);
		global::System.ReadOnlySpan<byte> newPath;
		int mountNameLength;
		Result result = PathFormatter.SkipMountName(out newPath, out mountNameLength, value);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!WindowsPath.IsWindowsPath(newPath, allowForwardSlashForUnc: true))
		{
			Replace(SpanHelpers.AsByteSpan(ref fspPath).Slice(0, 768), 92, 47);
		}
		else if ((mountNameLength == 0 || StringUtils.Compare(path, CommonMountNames.HostRootFileSystemMountName, CommonMountNames.HostRootFileSystemMountName.Length) == 0) && WindowsPath.IsUncPath(path.Slice(mountNameLength), checkForwardSlash: true, checkBackSlash: false))
		{
			SpanHelpers.AsByteSpan(ref fspPath)[mountNameLength] = 92;
			SpanHelpers.AsByteSpan(ref fspPath)[mountNameLength + 1] = 92;
		}
		return Result.Success;
	}

	public unsafe static bool IsDirectoryPath(global::System.ReadOnlySpan<byte> path)
	{
		if (path.Length < 1 || *(byte*)path[0] == 0)
		{
			return false;
		}
		int length = StringUtils.GetLength(path);
		if (*(byte*)path[length - 1] != 47)
		{
			return *(byte*)path[length - 1] == 92;
		}
		return true;
	}

	public static bool IsDirectoryPath([In][RequiresLocation] ref FspPath path)
	{
		return IsDirectoryPath(SpanHelpers.AsReadOnlyByteSpan(ref path));
	}

	public unsafe static Result CheckUtf8(global::System.ReadOnlySpan<byte> path)
	{
		uint reference = 0u;
		global::System.Span<byte> span = SpanHelpers.AsByteSpan<uint>(ref reference);
		global::System.ReadOnlySpan<byte> source = path;
		while (source.Length > 0 && *(bool*)source[0])
		{
			span.Clear();
			if (CharacterEncoding.PickOutCharacterFromUtf8String(span, ref source) != 0)
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			if (CharacterEncoding.ConvertCharacterUtf8ToUtf32(out var _, global::System.Span<byte>.op_Implicit(span)) != 0)
			{
				return ResultFs.InvalidPathFormat.Log();
			}
		}
		return Result.Success;
	}

	public static Result CheckInvalidCharacter(byte c)
	{
		if (((uint)c <= 63u && ((1L << (int)c) & -3170529739622318080L) != 0L) || c == 124)
		{
			return ResultFs.InvalidCharacter.Log();
		}
		return Result.Success;
	}

	public unsafe static Result CheckInvalidBackslash(out bool containsBackslash, global::System.ReadOnlySpan<byte> path, bool allowBackslash)
	{
		containsBackslash = false;
		for (int i = 0; i < path.Length && *(bool*)path[i]; i++)
		{
			if (*(byte*)path[i] == 92)
			{
				containsBackslash = true;
				if (!allowBackslash)
				{
					return ResultFs.InvalidCharacter.Log();
				}
			}
		}
		return Result.Success;
	}

	public unsafe static Result CheckEntryNameBytes(global::System.ReadOnlySpan<byte> path, int maxEntryLength)
	{
		int num = 0;
		for (int i = 0; i < path.Length && *(bool*)path[i]; i++)
		{
			num++;
			if (*(byte*)path[i] == 47 || *(byte*)path[i] == 92)
			{
				num = 0;
			}
			if (num >= maxEntryLength)
			{
				return ResultFs.TooLongPath.Log();
			}
		}
		return Result.Success;
	}

	public static bool IsSubPath(global::System.ReadOnlySpan<byte> lhs, global::System.ReadOnlySpan<byte> rhs)
	{
		if (WindowsPath.IsUncPath(lhs) && !WindowsPath.IsUncPath(rhs))
		{
			return false;
		}
		if (!WindowsPath.IsUncPath(lhs) && WindowsPath.IsUncPath(rhs))
		{
			return false;
		}
		if (lhs.At(0) == 47 && lhs.At(1) == 0 && rhs.At(0) == 47 && rhs.At(1) != 0)
		{
			return true;
		}
		if (rhs.At(0) == 47 && rhs.At(1) == 0 && lhs.At(0) == 47 && lhs.At(1) != 0)
		{
			return true;
		}
		int num = 0;
		while (true)
		{
			if (lhs.At(num) == 0)
			{
				return rhs.At(num) == 47;
			}
			if (rhs.At(num) == 0)
			{
				return lhs.At(num) == 47;
			}
			if (lhs.At(num) != rhs.At(num))
			{
				break;
			}
			num++;
		}
		return false;
	}

	public static bool IsPathAbsolute(global::System.ReadOnlySpan<byte> path)
	{
		if (WindowsPath.IsWindowsPath(path, allowForwardSlashForUnc: false))
		{
			return true;
		}
		return path.At(0) == 47;
	}

	public static bool IsPathRelative(global::System.ReadOnlySpan<byte> path)
	{
		if (path.At(0) != 0)
		{
			return !IsPathAbsolute(path);
		}
		return false;
	}

	public static bool IsPathStartWithCurrentDirectory(global::System.ReadOnlySpan<byte> path)
	{
		if (!IsCurrentDirectory(path))
		{
			return IsParentDirectory(path);
		}
		return true;
	}
}
