using System;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Fs;

/// <summary>
/// Contains functions for working with Windows paths.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public static class WindowsPath
{
	private const int WindowsDriveLength = 2;

	private const int UncPathPrefixLength = 2;

	private const int DosDevicePathPrefixLength = 4;

	public static int GetCodePointByteLength(byte firstCodeUnit)
	{
		if ((firstCodeUnit & 0x80) == 0)
		{
			return 1;
		}
		if ((firstCodeUnit & 0xE0) == 192)
		{
			return 2;
		}
		if ((firstCodeUnit & 0xF0) == 224)
		{
			return 3;
		}
		if ((firstCodeUnit & 0xF8) == 240)
		{
			return 4;
		}
		return 0;
	}

	private unsafe static bool IsUncPathImpl(global::System.ReadOnlySpan<byte> path, bool checkForwardSlash, bool checkBackSlash)
	{
		if ((uint)path.Length < 2u)
		{
			return false;
		}
		if (checkForwardSlash && *(byte*)path[0] == 47 && *(byte*)path[1] == 47)
		{
			return true;
		}
		if (checkBackSlash && *(byte*)path[0] == 92)
		{
			return *(byte*)path[1] == 92;
		}
		return false;
	}

	private unsafe static bool IsUncPathImpl(global::System.ReadOnlySpan<char> path, bool checkForwardSlash, bool checkBackSlash)
	{
		if ((uint)path.Length < 2u)
		{
			return false;
		}
		if (checkForwardSlash && *(ushort*)path[0] == 47 && *(ushort*)path[1] == 47)
		{
			return true;
		}
		if (checkBackSlash && *(ushort*)path[0] == 92)
		{
			return *(ushort*)path[1] == 92;
		}
		return false;
	}

	private unsafe static int GetUncPathPrefixLengthImpl(global::System.ReadOnlySpan<byte> path, bool checkForwardSlash)
	{
		int num = 0;
		int i;
		for (i = 0; i < path.Length && *(bool*)path[i]; i++)
		{
			if (checkForwardSlash && *(byte*)path[i] == 47)
			{
				num++;
			}
			if (*(byte*)path[i] == 92)
			{
				num++;
			}
			if (num == 4)
			{
				return i;
			}
		}
		return i;
	}

	private unsafe static int GetUncPathPrefixLengthImpl(global::System.ReadOnlySpan<char> path, bool checkForwardSlash)
	{
		int num = 0;
		int i;
		for (i = 0; i < path.Length && *(ushort*)path[i] != 0; i++)
		{
			if (checkForwardSlash && *(ushort*)path[i] == 47)
			{
				num++;
			}
			if (*(ushort*)path[i] == 92)
			{
				num++;
			}
			if (num == 4)
			{
				return i;
			}
		}
		return i;
	}

	private unsafe static bool IsDosDevicePathImpl(global::System.ReadOnlySpan<byte> path)
	{
		if ((uint)path.Length < 4u)
		{
			return false;
		}
		if (*(byte*)path[0] == 92 && *(byte*)path[1] == 92 && (*(byte*)path[2] == 46 || *(byte*)path[2] == 63))
		{
			if (*(byte*)path[3] != 47)
			{
				return *(byte*)path[3] == 92;
			}
			return true;
		}
		return false;
	}

	private unsafe static bool IsDosDevicePathImpl(global::System.ReadOnlySpan<char> path)
	{
		if ((uint)path.Length < 4u)
		{
			return false;
		}
		if (*(ushort*)path[0] == 92 && *(ushort*)path[1] == 92 && (*(ushort*)path[2] == 46 || *(ushort*)path[2] == 63))
		{
			if (*(ushort*)path[3] != 47)
			{
				return *(ushort*)path[3] == 92;
			}
			return true;
		}
		return false;
	}

	public unsafe static bool IsWindowsDrive(global::System.ReadOnlySpan<byte> path)
	{
		if ((uint)path.Length < 2u)
		{
			return false;
		}
		if ((0xDF & *(byte*)path[0]) - 65 <= 25)
		{
			return *(byte*)path[1] == 58;
		}
		return false;
	}

	public static bool IsUncPath(global::System.ReadOnlySpan<byte> path)
	{
		return IsUncPathImpl(path, checkForwardSlash: true, checkBackSlash: true);
	}

	public static bool IsUncPath(global::System.ReadOnlySpan<byte> path, bool checkForwardSlash, bool checkBackSlash)
	{
		return IsUncPathImpl(path, checkForwardSlash, checkBackSlash);
	}

	public static int GetUncPathPrefixLength(global::System.ReadOnlySpan<byte> path)
	{
		return GetUncPathPrefixLengthImpl(path, checkForwardSlash: true);
	}

	public static bool IsDosDevicePath(global::System.ReadOnlySpan<byte> path)
	{
		return IsDosDevicePathImpl(path);
	}

	public static int GetDosDevicePathPrefixLength()
	{
		return 4;
	}

	public static bool IsWindowsPath(global::System.ReadOnlySpan<byte> path, bool allowForwardSlashForUnc)
	{
		if (!IsWindowsDrive(path) && !IsDosDevicePath(path))
		{
			return IsUncPath(path, allowForwardSlashForUnc, checkBackSlash: true);
		}
		return true;
	}

	public static int GetWindowsSkipLength(global::System.ReadOnlySpan<byte> path)
	{
		if (IsDosDevicePath(path))
		{
			return GetDosDevicePathPrefixLength();
		}
		if (IsWindowsDrive(path))
		{
			return 2;
		}
		if (IsUncPath(path))
		{
			return GetUncPathPrefixLength(path);
		}
		return 0;
	}

	public static bool IsDosDelimiterW(char c)
	{
		if (c != '/')
		{
			return c == '\\';
		}
		return true;
	}

	public unsafe static bool IsWindowsDriveW(global::System.ReadOnlySpan<char> path)
	{
		if ((uint)path.Length < 2u)
		{
			return false;
		}
		if ((0xDF & *(ushort*)path[0]) - 65 <= 25)
		{
			return *(ushort*)path[1] == 58;
		}
		return false;
	}

	public static bool IsUncPathW(global::System.ReadOnlySpan<char> path)
	{
		return IsUncPathImpl(path, checkForwardSlash: true, checkBackSlash: true);
	}

	public static int GetUncPathPrefixLengthW(global::System.ReadOnlySpan<char> path)
	{
		return GetUncPathPrefixLengthImpl(path, checkForwardSlash: true);
	}

	public static bool IsDosDevicePathW(global::System.ReadOnlySpan<char> path)
	{
		return IsDosDevicePathImpl(path);
	}

	public static bool IsWindowsPathW(global::System.ReadOnlySpan<char> path)
	{
		if (!IsWindowsDriveW(path) && !IsUncPathW(path))
		{
			return IsDosDevicePathW(path);
		}
		return true;
	}

	public unsafe static Result CheckCharacterCountForWindows(global::System.ReadOnlySpan<byte> path, int maxNameLength, int maxPathLength)
	{
		global::System.ReadOnlySpan<byte> source = path;
		int num = 0;
		int num2 = 0;
		while (source.Length > 1 && *(bool*)source[0])
		{
			int num3 = ((GetCodePointByteLength(*(byte*)source[0]) < 4) ? 1 : 2);
			int reference = 0;
			if (CharacterEncoding.PickOutCharacterFromUtf8String(SpanHelpers.AsByteSpan<int>(ref reference), ref source) != 0)
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			if (CharacterEncoding.ConvertCharacterUtf8ToUtf32(out var destination, SpanHelpers.AsReadOnlyByteSpan<int>(ref reference)) != 0)
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			num += num3;
			num2 += num3;
			if (destination == 47 || destination == 92)
			{
				num = 0;
			}
			if (maxNameLength > 0 && num > maxNameLength)
			{
				return ResultFs.TooLongPath.Log();
			}
			if (maxPathLength > 0 && num2 > maxPathLength)
			{
				return ResultFs.TooLongPath.Log();
			}
		}
		return Result.Success;
	}
}
