using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Fs;

/// <summary>
/// Contains functions for working with path formatting and normalization.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public static class PathFormatter
{
	private static global::System.ReadOnlySpan<byte> InvalidCharacter => (global::System.ReadOnlySpan<byte>)new byte[6] { 58, 42, 63, 60, 62, 124 };

	private static global::System.ReadOnlySpan<byte> InvalidCharacterForHostName => (global::System.ReadOnlySpan<byte>)new byte[6] { 58, 42, 60, 62, 124, 36 };

	private static global::System.ReadOnlySpan<byte> InvalidCharacterForMountName => (global::System.ReadOnlySpan<byte>)new byte[5] { 42, 63, 60, 62, 124 };

	[MethodImpl(256)]
	private unsafe static Result CheckHostName(global::System.ReadOnlySpan<byte> name)
	{
		if (name.Length == 2 && *(byte*)name[0] == 46 && *(byte*)name[1] == 46)
		{
			return ResultFs.InvalidPathFormat.Log();
		}
		for (int i = 0; i < name.Length; i++)
		{
			global::System.ReadOnlySpan<byte> invalidCharacterForHostName = InvalidCharacterForHostName;
			for (int j = 0; j < invalidCharacterForHostName.Length; j++)
			{
				byte b = *(byte*)invalidCharacterForHostName[j];
				if (*(byte*)name[i] == b)
				{
					return ResultFs.InvalidCharacter.Log();
				}
			}
		}
		return Result.Success;
	}

	private unsafe static Result CheckSharedName(global::System.ReadOnlySpan<byte> name)
	{
		if (name.Length == 1 && *(byte*)name[0] == 46)
		{
			return ResultFs.InvalidPathFormat.Log();
		}
		if (name.Length == 2 && *(byte*)name[0] == 46 && *(byte*)name[1] == 46)
		{
			return ResultFs.InvalidPathFormat.Log();
		}
		for (int i = 0; i < name.Length; i++)
		{
			global::System.ReadOnlySpan<byte> invalidCharacter = InvalidCharacter;
			for (int j = 0; j < invalidCharacter.Length; j++)
			{
				byte b = *(byte*)invalidCharacter[j];
				if (*(byte*)name[i] == b)
				{
					return ResultFs.InvalidCharacter.Log();
				}
			}
		}
		return Result.Success;
	}

	public unsafe static Result ParseMountName(out global::System.ReadOnlySpan<byte> newPath, out int mountNameLength, global::System.Span<byte> outMountNameBuffer, global::System.ReadOnlySpan<byte> path)
	{
		UnsafeHelpers.SkipParamInit<int>(out mountNameLength);
		newPath = default(global::System.ReadOnlySpan<byte>);
		int num = ((outMountNameBuffer.Length == 0) ? 16 : Math.Min(outMountNameBuffer.Length, 16));
		int i;
		for (i = 0; i < num && path.At(i) != 0; i++)
		{
			switch (*(byte*)path[i])
			{
			case 58:
				break;
			case 47:
			case 92:
				newPath = path;
				mountNameLength = 0;
				return Result.Success;
			default:
				continue;
			}
			i++;
			break;
		}
		if (i <= 2 || *(byte*)path[i - 1] != 58)
		{
			newPath = path;
			mountNameLength = 0;
			return Result.Success;
		}
		for (int j = 0; j < i; j++)
		{
			global::System.ReadOnlySpan<byte> invalidCharacterForMountName = InvalidCharacterForMountName;
			for (int k = 0; k < invalidCharacterForMountName.Length; k++)
			{
				byte b = *(byte*)invalidCharacterForMountName[k];
				if (path.At(j) == b)
				{
					return ResultFs.InvalidCharacter.Log();
				}
			}
		}
		if (!outMountNameBuffer.IsEmpty)
		{
			if (i >= outMountNameBuffer.Length)
			{
				return ResultFs.TooLongPath.Log();
			}
			path.Slice(0, i).CopyTo(outMountNameBuffer);
			outMountNameBuffer[i] = 0;
		}
		newPath = path.Slice(i);
		mountNameLength = i;
		return Result.Success;
	}

	public static Result SkipMountName(out global::System.ReadOnlySpan<byte> newPath, out int mountNameLength, global::System.ReadOnlySpan<byte> path)
	{
		return ParseMountName(out newPath, out mountNameLength, global::System.Span<byte>.Empty, path);
	}

	private unsafe static Result ParseWindowsPathImpl(out global::System.ReadOnlySpan<byte> newPath, out int windowsPathLength, global::System.Span<byte> normalizeBuffer, global::System.ReadOnlySpan<byte> path, bool hasMountName)
	{
		UnsafeHelpers.SkipParamInit<int>(out windowsPathLength);
		newPath = default(global::System.ReadOnlySpan<byte>);
		if (normalizeBuffer.Length != 0)
		{
			normalizeBuffer[0] = 0;
		}
		global::System.ReadOnlySpan<byte> span = path;
		if (hasMountName && path.At(0) == 47)
		{
			if (path.At(1) == 92 && path.At(2) == 92)
			{
				if (normalizeBuffer.Length == 0)
				{
					return ResultFs.NotNormalized.Log();
				}
				span = path.Slice(1);
			}
			else if (WindowsPath.IsWindowsDrive(path.Slice(1)))
			{
				if (normalizeBuffer.Length == 0)
				{
					return ResultFs.NotNormalized.Log();
				}
				span = path.Slice(1);
			}
		}
		if (WindowsPath.IsWindowsDrive(span))
		{
			int i;
			for (i = 2; span.At(i) != 0; i++)
			{
				global::System.ReadOnlySpan<byte> invalidCharacter = InvalidCharacter;
				for (int j = 0; j < invalidCharacter.Length; j++)
				{
					byte b = *(byte*)invalidCharacter[j];
					if (*(byte*)span[i] == b)
					{
						return ResultFs.InvalidCharacter.Log();
					}
				}
				if (*(byte*)span[i] == 47 || *(byte*)span[i] == 92)
				{
					break;
				}
			}
			if (normalizeBuffer.IsEmpty)
			{
				for (int k = 0; k < i; k++)
				{
					if (*(byte*)span[k] == 92)
					{
						return ResultFs.NotNormalized.Log();
					}
				}
			}
			if (!normalizeBuffer.IsEmpty)
			{
				if (i >= normalizeBuffer.Length)
				{
					return ResultFs.TooLongPath.Log();
				}
				span.Slice(0, i).CopyTo(normalizeBuffer);
				normalizeBuffer[i] = 0;
				PathUtility.Replace(normalizeBuffer.Slice(0, i), 92, 47);
			}
			newPath = span.Slice(i);
			windowsPathLength = i;
			return Result.Success;
		}
		if (WindowsPath.IsDosDevicePath(span))
		{
			int dosDevicePathPrefixLength = WindowsPath.GetDosDevicePathPrefixLength();
			dosDevicePathPrefixLength = ((!WindowsPath.IsWindowsDrive(span.Slice(dosDevicePathPrefixLength))) ? (dosDevicePathPrefixLength - 1) : (dosDevicePathPrefixLength + 2));
			if (!normalizeBuffer.IsEmpty)
			{
				if (dosDevicePathPrefixLength >= normalizeBuffer.Length)
				{
					return ResultFs.TooLongPath.Log();
				}
				span.Slice(0, dosDevicePathPrefixLength).CopyTo(normalizeBuffer);
				normalizeBuffer[dosDevicePathPrefixLength] = 0;
				PathUtility.Replace(normalizeBuffer.Slice(0, dosDevicePathPrefixLength), 47, 92);
			}
			newPath = span.Slice(dosDevicePathPrefixLength);
			windowsPathLength = dosDevicePathPrefixLength;
			return Result.Success;
		}
		if (WindowsPath.IsUncPath(span, checkForwardSlash: false, checkBackSlash: true))
		{
			global::System.ReadOnlySpan<byte> readOnlySpan = span;
			if (span.At(2) == 47 || span.At(2) == 92)
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			int num = 0;
			int l;
			for (l = 2; span.At(l) != 0; l++)
			{
				if (span.At(l) != 47 && span.At(l) != 92)
				{
					continue;
				}
				Result result;
				if (num != 0)
				{
					result = CheckSharedName(span.Slice(num, l - num));
					if (result.IsFailure())
					{
						return result.Miss();
					}
					readOnlySpan = span.Slice(l);
					break;
				}
				if (span.At(l + 1) == 47 || span.At(l + 1) == 92)
				{
					return ResultFs.InvalidPathFormat.Log();
				}
				result = CheckHostName(span.Slice(2, l - 2));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				num = l + 1;
			}
			if (num == l)
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			if (num != 0 && readOnlySpan == span)
			{
				Result result = CheckSharedName(span.Slice(num, l - num));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				readOnlySpan = span.Slice(l);
			}
			int num2 = (int)(nint)global::System.Runtime.CompilerServices.Unsafe.ByteOffset<byte>(ref MemoryMarshal.GetReference<byte>(span), ref MemoryMarshal.GetReference<byte>(readOnlySpan));
			if (normalizeBuffer.IsEmpty)
			{
				for (int m = 0; m < num2; m++)
				{
					if (*(byte*)span[m] == 47)
					{
						return ResultFs.NotNormalized.Log();
					}
				}
			}
			if (!normalizeBuffer.IsEmpty)
			{
				if (num2 >= normalizeBuffer.Length)
				{
					return ResultFs.TooLongPath.Log();
				}
				span.Slice(0, num2).CopyTo(normalizeBuffer);
				normalizeBuffer[num2] = 0;
				PathUtility.Replace(normalizeBuffer.Slice(0, num2), 47, 92);
			}
			newPath = readOnlySpan;
			windowsPathLength = num2;
			return Result.Success;
		}
		newPath = path;
		windowsPathLength = 0;
		return Result.Success;
	}

	public static Result ParseWindowsPath(out global::System.ReadOnlySpan<byte> newPath, out int windowsPathLength, global::System.Span<byte> normalizeBuffer, global::System.ReadOnlySpan<byte> path, bool hasMountName)
	{
		return ParseWindowsPathImpl(out newPath, out windowsPathLength, normalizeBuffer, path, hasMountName);
	}

	public static Result SkipWindowsPath(out global::System.ReadOnlySpan<byte> newPath, out int windowsPathLength, out bool isNormalized, global::System.ReadOnlySpan<byte> path, bool hasMountName)
	{
		isNormalized = true;
		Result result = ParseWindowsPathImpl(out newPath, out windowsPathLength, global::System.Span<byte>.Empty, path, hasMountName);
		if (!result.IsSuccess())
		{
			if (!ResultFs.NotNormalized.Includes(result))
			{
				return result;
			}
			isNormalized = false;
		}
		return Result.Success;
	}

	private static Result ParseRelativeDotPathImpl(out global::System.ReadOnlySpan<byte> newPath, out int length, global::System.Span<byte> relativePathBuffer, global::System.ReadOnlySpan<byte> path)
	{
		UnsafeHelpers.SkipParamInit<int>(out length);
		newPath = default(global::System.ReadOnlySpan<byte>);
		if (relativePathBuffer.Length != 0)
		{
			relativePathBuffer[0] = 0;
		}
		if (path.At(0) == 46 && (path.At(1) == 0 || path.At(1) == 47 || path.At(1) == 92))
		{
			if (relativePathBuffer.Length != 0)
			{
				if (relativePathBuffer.Length < 2)
				{
					return ResultFs.TooLongPath.Log();
				}
				relativePathBuffer[0] = 46;
				relativePathBuffer[1] = 0;
			}
			newPath = path.Slice(1);
			length = 1;
			return Result.Success;
		}
		if (path.At(0) == 46 && path.At(1) == 46)
		{
			return ResultFs.DirectoryUnobtainable.Log();
		}
		newPath = path;
		length = 0;
		return Result.Success;
	}

	public static Result ParseRelativeDotPath(out global::System.ReadOnlySpan<byte> newPath, out int length, global::System.Span<byte> relativePathBuffer, global::System.ReadOnlySpan<byte> path)
	{
		return ParseRelativeDotPathImpl(out newPath, out length, relativePathBuffer, path);
	}

	public static Result SkipRelativeDotPath(out global::System.ReadOnlySpan<byte> newPath, out int length, global::System.ReadOnlySpan<byte> path)
	{
		return ParseRelativeDotPathImpl(out newPath, out length, global::System.Span<byte>.Empty, path);
	}

	public unsafe static Result IsNormalized(out bool isNormalized, out int normalizedLength, global::System.ReadOnlySpan<byte> path, PathFlags flags)
	{
		UnsafeHelpers.SkipParamInit<bool, int>(out isNormalized, out normalizedLength);
		Result result = PathUtility.CheckUtf8(path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		global::System.ReadOnlySpan<byte> newPath = path;
		int num = 0;
		if (path.At(0) == 0)
		{
			if (!flags.IsEmptyPathAllowed())
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			isNormalized = true;
			normalizedLength = 0;
			return Result.Success;
		}
		if (path.At(0) != 47 && !flags.IsWindowsPathAllowed() && !flags.IsRelativePathAllowed() && !flags.IsMountNameAllowed())
		{
			return ResultFs.InvalidPathFormat.Log();
		}
		if (WindowsPath.IsWindowsPath(path, allowForwardSlashForUnc: false) && !flags.IsWindowsPathAllowed())
		{
			return ResultFs.InvalidPathFormat.Log();
		}
		bool hasMountName = false;
		result = SkipMountName(out newPath, out var mountNameLength, newPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (mountNameLength != 0)
		{
			if (!flags.IsMountNameAllowed())
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			num += mountNameLength;
			hasMountName = true;
		}
		if (newPath.At(0) != 47 && !PathUtility.IsPathStartWithCurrentDirectory(newPath) && !WindowsPath.IsWindowsPath(newPath, allowForwardSlashForUnc: false))
		{
			if (!flags.IsRelativePathAllowed() || !PathUtility.CheckInvalidCharacter(newPath.At(0)).IsSuccess())
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			isNormalized = false;
			return Result.Success;
		}
		bool flag = false;
		result = SkipRelativeDotPath(out newPath, out var length, newPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (length != 0)
		{
			if (!flags.IsRelativePathAllowed())
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			num += length;
			if (newPath.At(0) == 0)
			{
				isNormalized = true;
				normalizedLength = num;
				return Result.Success;
			}
			flag = true;
		}
		result = SkipWindowsPath(out newPath, out var windowsPathLength, out var isNormalized2, newPath, hasMountName);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!isNormalized2)
		{
			if (!flags.IsWindowsPathAllowed())
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			isNormalized = false;
			return Result.Success;
		}
		if (windowsPathLength != 0)
		{
			if (!flags.IsWindowsPathAllowed())
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			num += windowsPathLength;
			if (flag)
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			if (newPath.At(0) == 0)
			{
				isNormalized = false;
				return Result.Success;
			}
			for (int i = 0; i < newPath.Length; i++)
			{
				if (*(byte*)newPath[i] == 92)
				{
					isNormalized = false;
					return Result.Success;
				}
			}
		}
		if (flags.IsBackslashAllowed() && PathNormalizer.IsParentDirectoryPathReplacementNeeded(newPath))
		{
			isNormalized = false;
			return Result.Success;
		}
		result = PathUtility.CheckInvalidBackslash(out var containsBackslash, newPath, flags.IsWindowsPathAllowed() || flags.IsBackslashAllowed());
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (containsBackslash && !flags.IsBackslashAllowed())
		{
			isNormalized = false;
			return Result.Success;
		}
		result = PathNormalizer.IsNormalized(out isNormalized, out var outNormalizedLength, newPath, flags.IsInvalidCharacterAllowed());
		if (result.IsFailure())
		{
			return result.Miss();
		}
		num += outNormalizedLength;
		normalizedLength = num;
		return Result.Success;
	}

	public static Result Normalize(global::System.Span<byte> outputBuffer, global::System.ReadOnlySpan<byte> path, PathFlags flags)
	{
		global::System.ReadOnlySpan<byte> span = path;
		int num = 0;
		bool isWindowsPath = false;
		if (path.At(0) == 0)
		{
			if (!flags.IsEmptyPathAllowed())
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			if (outputBuffer.Length != 0)
			{
				outputBuffer[0] = 0;
			}
			return Result.Success;
		}
		bool hasMountName = false;
		Result result;
		if (flags.IsMountNameAllowed())
		{
			result = ParseMountName(out span, out var mountNameLength, outputBuffer.Slice(num), span);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num += mountNameLength;
			hasMountName = mountNameLength != 0;
		}
		bool isDriveRelativePath = false;
		Result result2;
		if (span.At(0) != 47 && !PathUtility.IsPathStartWithCurrentDirectory(span) && !WindowsPath.IsWindowsPath(span, allowForwardSlashForUnc: false))
		{
			if (flags.IsRelativePathAllowed())
			{
				result2 = PathUtility.CheckInvalidCharacter(span.At(0));
				if (result2.IsSuccess())
				{
					outputBuffer[num++] = 46;
					isDriveRelativePath = true;
					goto IL_00df;
				}
			}
			return ResultFs.InvalidPathFormat.Log();
		}
		goto IL_00df;
		IL_00df:
		if (flags.IsRelativePathAllowed())
		{
			if (num >= outputBuffer.Length)
			{
				return ResultFs.TooLongPath.Log();
			}
			result = ParseRelativeDotPath(out span, out var length, outputBuffer.Slice(num), span);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num += length;
			if (span.At(0) == 0)
			{
				if (num >= outputBuffer.Length)
				{
					return ResultFs.TooLongPath.Log();
				}
				outputBuffer[num] = 0;
				return Result.Success;
			}
		}
		if (flags.IsWindowsPathAllowed())
		{
			global::System.ReadOnlySpan<byte> readOnlySpan = span;
			if (num >= outputBuffer.Length)
			{
				return ResultFs.TooLongPath.Log();
			}
			result = ParseWindowsPath(out span, out var windowsPathLength, outputBuffer.Slice(num), span, hasMountName);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num += windowsPathLength;
			if (span.At(0) == 0)
			{
				if (num + 1 >= outputBuffer.Length)
				{
					return ResultFs.TooLongPath.Log();
				}
				outputBuffer[num] = 47;
				outputBuffer[num + 1] = 0;
				return Result.Success;
			}
			if ((int)(nint)global::System.Runtime.CompilerServices.Unsafe.ByteOffset<byte>(ref MemoryMarshal.GetReference<byte>(readOnlySpan), ref MemoryMarshal.GetReference<byte>(span)) > 0)
			{
				isWindowsPath = true;
			}
		}
		result = PathUtility.CheckInvalidBackslash(out var containsBackslash, span, flags.IsWindowsPathAllowed() || flags.IsBackslashAllowed());
		if (result.IsFailure())
		{
			return result.Miss();
		}
		byte[] array = null;
		try
		{
			if (containsBackslash && flags.IsWindowsPathAllowed())
			{
				array = ArrayPool<byte>.Shared.Rent(path.Length);
				StringUtils.Copy(global::System.Span<byte>.op_Implicit(array), path);
				PathUtility.Replace(global::System.Span<byte>.op_Implicit(array), 92, 47);
				int num2 = (int)(nint)global::System.Runtime.CompilerServices.Unsafe.ByteOffset<byte>(ref MemoryMarshal.GetReference<byte>(path), ref MemoryMarshal.GetReference<byte>(span));
				span = global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(array, num2));
			}
			result = PathNormalizer.Normalize(outputBuffer.Slice(num), out var _, span, isWindowsPath, isDriveRelativePath, flags.IsInvalidCharacterAllowed());
			result2 = ((!result.IsFailure()) ? Result.Success : result.Miss());
		}
		finally
		{
			if (array != null)
			{
				ArrayPool<byte>.Shared.Return(array, false);
			}
		}
		return result2;
	}

	public static Result CheckPathFormat(global::System.ReadOnlySpan<byte> path, PathFlags flags)
	{
		return Result.Success;
	}
}
