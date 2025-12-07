using System;
using LibHac.Common;
using LibHac.Diag;

namespace LibHac.Fs;

/// <summary>
/// Contains functions for doing with basic path normalization.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public static class PathNormalizer
{
	private enum PathState
	{
		Initial,
		Normal,
		FirstSeparator,
		Separator,
		CurrentDir,
		ParentDir
	}

	public static Result Normalize(global::System.Span<byte> outputBuffer, out int length, global::System.ReadOnlySpan<byte> path, bool isWindowsPath, bool isDriveRelativePath)
	{
		return Normalize(outputBuffer, out length, path, isWindowsPath, isDriveRelativePath, allowAllCharacters: false);
	}

	public unsafe static Result Normalize(global::System.Span<byte> outputBuffer, out int length, global::System.ReadOnlySpan<byte> path, bool isWindowsPath, bool isDriveRelativePath, bool allowAllCharacters)
	{
		UnsafeHelpers.SkipParamInit<int>(out length);
		global::System.ReadOnlySpan<byte> span = path;
		int num = 0;
		int i = 0;
		if (path.At(0) != 47)
		{
			if (!isDriveRelativePath)
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			outputBuffer[num++] = 47;
		}
		RentedArray<byte> rentedArray = default(RentedArray<byte>);
		try
		{
			if (IsParentDirectoryPathReplacementNeeded(span))
			{
				rentedArray = new RentedArray<byte>(769);
				ReplaceParentDirectoryPath(rentedArray.Span, span);
				U8Span value = new U8Span(global::System.Span<byte>.op_Implicit(rentedArray.Span));
				span = value;
			}
			bool flag = false;
			int j;
			Result result;
			for (; span.At(i) != 0; i += j)
			{
				if (*(byte*)span[i] == 47)
				{
					do
					{
						i++;
					}
					while (span.At(i) == 47);
					if (span.At(i) == 0)
					{
						break;
					}
					if (!flag)
					{
						if (num + 1 == outputBuffer.Length)
						{
							outputBuffer[num] = 0;
							length = num;
							return ResultFs.TooLongPath.Log();
						}
						outputBuffer[num++] = 47;
					}
					flag = false;
				}
				for (j = 0; span.At(i + j) != 47 && span.At(i + j) != 0; j++)
				{
					if (!allowAllCharacters)
					{
						result = PathUtility.CheckInvalidCharacter(*(byte*)span[i + j]);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
				}
				if (PathUtility.IsCurrentDirectory(span.Slice(i)))
				{
					flag = true;
					continue;
				}
				if (PathUtility.IsParentDirectory(span.Slice(i)))
				{
					if (num == 1)
					{
						if (!isWindowsPath)
						{
							return ResultFs.DirectoryUnobtainable.Log();
						}
						num--;
					}
					else
					{
						num -= 2;
						while (outputBuffer[num] != 47)
						{
							num--;
							if (num == 0)
							{
								break;
							}
						}
					}
					if (isWindowsPath)
					{
					}
					continue;
				}
				if (num + j + 1 > outputBuffer.Length)
				{
					int num2 = outputBuffer.Length - 1 - num;
					for (int k = 0; k < num2; k++)
					{
						outputBuffer[num++] = *(byte*)span[i + k];
					}
					outputBuffer[num] = 0;
					length = num;
					return ResultFs.TooLongPath.Log();
				}
				for (int l = 0; l < j; l++)
				{
					outputBuffer[num++] = *(byte*)span[i + l];
				}
			}
			if (flag)
			{
				num--;
			}
			if (num == 0 && outputBuffer.Length != 0)
			{
				num = 1;
				outputBuffer[0] = 47;
			}
			if (outputBuffer.Length < num - 1)
			{
				return ResultFs.TooLongPath.Log();
			}
			outputBuffer[num] = 0;
			result = IsNormalized(out var _, out var _, global::System.Span<byte>.op_Implicit(outputBuffer), allowAllCharacters);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			length = num;
			return Result.Success;
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	/// <summary>
	/// Checks if a given path is normalized. Path must be a basic path, starting with a directory separator
	/// and not containing any sort of prefix such as a mount name.
	/// </summary>
	/// <param name="isNormalized">When this function returns <see cref="P:LibHac.Result.Success" />,
	/// contains <see langword="true" /> if the path is normalized or <see langword="false" /> if it is not.
	/// Contents are undefined if the function does not return <see cref="P:LibHac.Result.Success" />.
	/// </param>
	/// <param name="outNormalizedLength">When this function returns <see cref="P:LibHac.Result.Success" /> and
	/// <paramref name="isNormalized" /> is <see langword="true" />, contains the length of the normalized path.
	/// Contents are undefined if the function does not return <see cref="P:LibHac.Result.Success" />
	/// or <paramref name="isNormalized" /> is <see langword="false" />.
	/// </param>
	/// <param name="path">The path to check.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidCharacter" />: The path contains an invalid character.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidPathFormat" />: The path is not in a valid format.</returns>
	public static Result IsNormalized(out bool isNormalized, out int outNormalizedLength, global::System.ReadOnlySpan<byte> path)
	{
		return IsNormalized(out isNormalized, out outNormalizedLength, path, allowAllCharacters: false);
	}

	public unsafe static Result IsNormalized(out bool isNormalized, out int outNormalizedLength, global::System.ReadOnlySpan<byte> path, bool allowAllCharacters)
	{
		UnsafeHelpers.SkipParamInit<bool, int>(out isNormalized, out outNormalizedLength);
		PathState pathState = PathState.Initial;
		int num = 0;
		for (int i = 0; i < path.Length; i++)
		{
			byte b = *(byte*)path[i];
			if (b == 0)
			{
				break;
			}
			num++;
			if (!allowAllCharacters && pathState != 0)
			{
				Result result = PathUtility.CheckInvalidCharacter(b);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			switch (pathState)
			{
			case PathState.Initial:
				if (b != 47)
				{
					return ResultFs.InvalidPathFormat.Log();
				}
				pathState = PathState.FirstSeparator;
				break;
			case PathState.Normal:
				if (b == 47)
				{
					pathState = PathState.Separator;
				}
				break;
			case PathState.FirstSeparator:
			case PathState.Separator:
			{
				int num2;
				switch (b)
				{
				case 47:
					isNormalized = false;
					return Result.Success;
				default:
					num2 = 1;
					break;
				case 46:
					num2 = 4;
					break;
				}
				pathState = (PathState)num2;
				break;
			}
			case PathState.CurrentDir:
			{
				int num3;
				switch (b)
				{
				case 47:
					isNormalized = false;
					return Result.Success;
				default:
					num3 = 1;
					break;
				case 46:
					num3 = 5;
					break;
				}
				pathState = (PathState)num3;
				break;
			}
			case PathState.ParentDir:
				if (b == 47)
				{
					isNormalized = false;
					return Result.Success;
				}
				pathState = PathState.Normal;
				break;
			default:
				Abort.UnexpectedDefault("IsNormalized");
				break;
			}
		}
		switch (pathState)
		{
		case PathState.Initial:
			return ResultFs.InvalidPathFormat.Log();
		case PathState.Normal:
		case PathState.FirstSeparator:
			isNormalized = true;
			break;
		case PathState.Separator:
		case PathState.CurrentDir:
		case PathState.ParentDir:
			isNormalized = false;
			break;
		default:
			Abort.UnexpectedDefault("IsNormalized");
			break;
		}
		outNormalizedLength = num;
		return Result.Success;
	}

	/// <summary>
	/// Checks if a path begins with / or \ and contains any of these patterns:
	/// "/..\", "\..\", "\../", "\..0" where '0' is the null terminator.
	/// </summary>
	public unsafe static bool IsParentDirectoryPathReplacementNeeded(global::System.ReadOnlySpan<byte> path)
	{
		if (path.Length == 0 || (*(byte*)path[0] != 47 && *(byte*)path[0] != 92))
		{
			return false;
		}
		for (int i = 0; i < path.Length - 2 && *(bool*)path[i]; i++)
		{
			byte b = path.At(i + 3);
			if (*(byte*)path[i] == 92 && *(byte*)path[i + 1] == 46 && *(byte*)path[i + 2] == 46 && (b == 47 || b == 92 || b == 0))
			{
				return true;
			}
			if ((*(byte*)path[i] == 47 || *(byte*)path[i] == 92) && *(byte*)path[i + 1] == 46 && *(byte*)path[i + 2] == 46 && b == 92)
			{
				return true;
			}
		}
		return false;
	}

	private unsafe static void ReplaceParentDirectoryPath(global::System.Span<byte> dest, global::System.ReadOnlySpan<byte> source)
	{
		dest[0] = 47;
		int num = 1;
		while (source.Length > num && *(bool*)source[num])
		{
			if (source.Length > num + 2 && (*(byte*)source[num - 1] == 47 || *(byte*)source[num - 1] == 92) && *(byte*)source[num] == 46 && *(byte*)source[num + 1] == 46 && (*(byte*)source[num + 2] == 47 || *(byte*)source[num + 2] == 92))
			{
				dest[num - 1] = 47;
				dest[num] = 46;
				dest[num + 1] = 46;
				dest[num + 2] = 47;
				num += 3;
				continue;
			}
			if (source.Length > num + 1 && *(byte*)source[num - 1] == 92 && *(byte*)source[num] == 46 && *(byte*)source[num + 1] == 46 && (source.Length == num + 2 || *(byte*)source[num + 2] == 0))
			{
				dest[num - 1] = 47;
				dest[num] = 46;
				dest[num + 1] = 46;
				num += 2;
				break;
			}
			dest[num] = *(byte*)source[num];
			num++;
		}
		dest[num] = 0;
	}
}
