using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Impl;
using LibHac.Fs.Shim;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Contains functions for managing mounted file systems.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public static class MountUtility
{
	/// <summary>
	/// Gets the mount name and non-mounted path components from a path that has a mount name.
	/// </summary>
	/// <param name="mountName">If the method returns successfully, contains the mount name of the provided path;
	/// otherwise the contents are undefined.</param>
	/// <param name="outSubPath">If the method returns successfully, contains the provided path without the
	/// mount name; otherwise the contents are undefined.</param>
	/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> to process.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidPathFormat" />: <paramref name="path" /> does not contain a sub path after
	/// the mount name that begins with <c>/</c> or <c>\</c>.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidMountName" />: <paramref name="path" /> contains an invalid mount name
	/// or does not have a mount name.</returns>
	private static Result GetMountNameAndSubPath(out MountName mountName, out U8Span outSubPath, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<MountName>(out mountName);
		outSubPath = default(U8Span);
		if (WindowsPath.IsWindowsDrive(path) || WindowsPath.IsUncPath(path))
		{
			StringUtils.Copy(mountName.Name, CommonMountNames.HostRootFileSystemMountName);
			mountName.Name[15] = 0;
			outSubPath = path;
			return Result.Success;
		}
		int num = FindMountNameDriveSeparator(path);
		if (num == 0)
		{
			return ResultFs.InvalidMountName.Log();
		}
		if (num > 15)
		{
			return ResultFs.InvalidMountName.Log();
		}
		if (num <= 0)
		{
			return ResultFs.InvalidMountName.Log();
		}
		U8Span u8Span = path.Slice(num + 1);
		if (u8Span.Length <= 0 || (u8Span[0] != 47 && u8Span[0] != 92))
		{
			return ResultFs.InvalidPathFormat.Log();
		}
		path.Value.Slice(0, num).CopyTo(mountName.Name);
		mountName.Name[num] = 0;
		outSubPath = u8Span;
		return Result.Success;
		[CompilerGenerated]
		static int FindMountNameDriveSeparator(U8Span path)
		{
			for (int i = 0; i < path.Length && i < 16; i++)
			{
				if (path[i] == 0)
				{
					return 0;
				}
				if (path[i] == 58)
				{
					return i;
				}
			}
			return 0;
		}
	}

	public static bool IsValidMountName(this FileSystemClientImpl fs, U8Span name)
	{
		if (name.IsEmpty())
		{
			return false;
		}
		if ((name.Length <= 1 || name[1] == 0) && ((97 <= name[0] && name[0] <= 122) || (65 <= name[0] && name[0] <= 90)))
		{
			return false;
		}
		int num = 0;
		for (int i = 0; i < name.Length && name[i] != 0; i++)
		{
			if (name[i] == 58 || name[i] == 47)
			{
				return false;
			}
			if (++num > 15)
			{
				return false;
			}
		}
		return Utf8StringUtil.VerifyUtf8String(name);
	}

	public static bool IsUsedReservedMountName(this FileSystemClientImpl fs, U8Span name)
	{
		if (name.Length > 0)
		{
			return name[0] == 64;
		}
		return false;
	}

	internal static Result FindFileSystem(this FileSystemClientImpl fs, out FileSystemAccessor fileSystem, out U8Span subPath, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<FileSystemAccessor>(out fileSystem);
		subPath = default(U8Span);
		if (path.IsNull())
		{
			return ResultFs.NullptrArgument.Log();
		}
		int length = StringUtils.GetLength(CommonMountNames.HostRootFileSystemMountName);
		if (StringUtils.Compare(path, CommonMountNames.HostRootFileSystemMountName, length) == 0)
		{
			return ResultFs.NotMounted.Log();
		}
		MountName mountName;
		Result mountNameAndSubPath = GetMountNameAndSubPath(out mountName, out subPath, path);
		if (mountNameAndSubPath.IsFailure())
		{
			return mountNameAndSubPath.Miss();
		}
		return fs.Find(out fileSystem, new U8Span(global::System.Span<byte>.op_Implicit(mountName.Name)));
	}

	public static Result CheckMountName(this FileSystemClientImpl fs, U8Span name)
	{
		if (name.IsNull())
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (fs.IsUsedReservedMountName(name))
		{
			return ResultFs.InvalidMountName.Log();
		}
		if (!fs.IsValidMountName(name))
		{
			return ResultFs.InvalidMountName.Log();
		}
		return Result.Success;
	}

	public static Result CheckMountNameAcceptingReservedMountName(this FileSystemClientImpl fs, U8Span name)
	{
		if (name.IsNull())
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (!fs.IsValidMountName(name))
		{
			return ResultFs.InvalidMountName.Log();
		}
		return Result.Success;
	}

	public static Result Unmount(this FileSystemClientImpl fs, U8Span mountName)
	{
		FileSystemAccessor fileSystem;
		Result result = fs.Find(out fileSystem, mountName);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fileSystem.IsFileDataCacheAttachable())
		{
			GlobalFileDataCacheAccessorReadableScopedPointer globalFileDataCacheAccessorReadableScopedPointer = new GlobalFileDataCacheAccessorReadableScopedPointer();
			try
			{
				if (fs.TryGetGlobalFileDataCacheAccessor(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<GlobalFileDataCacheAccessorReadableScopedPointer>(ref globalFileDataCacheAccessorReadableScopedPointer)))
				{
					fileSystem.PurgeFileDataCache(globalFileDataCacheAccessorReadableScopedPointer.Get());
				}
			}
			finally
			{
				((global::System.IDisposable)globalFileDataCacheAccessorReadableScopedPointer).Dispose();
			}
		}
		fs.Unregister(mountName);
		return Result.Success;
	}

	public static Result IsMounted(this FileSystemClientImpl fs, out bool isMounted, U8Span mountName)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isMounted);
		FileSystemAccessor fileSystem;
		Result result = fs.Find(out fileSystem, mountName);
		if (result.IsFailure())
		{
			if (!ResultFs.NotMounted.Includes(result))
			{
				return result;
			}
			isMounted = false;
		}
		else
		{
			isMounted = true;
		}
		return Result.Success;
	}

	public static void Unmount(this FileSystemClient fs, U8Span mountName)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledFileSystemAccessorAccessLog(mountName))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.Unmount(mountName);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(34);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "Unmount");
		}
		else
		{
			result = fs.Impl.Unmount(mountName);
		}
		fs.Impl.LogResultErrorMessage(result, "Unmount");
		Abort.DoAbortUnless(result.IsSuccess());
	}

	public static bool IsMounted(this FileSystemClient fs, U8Span mountName)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		Result result;
		bool isMounted;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledFileSystemAccessorAccessLog(mountName))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.IsMounted(out isMounted, mountName);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			global::System.ReadOnlySpan<byte> value = AccessLogImpl.ConvertFromBoolToAccessLogBooleanValue(isMounted);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogIsMounted)
				.Append(value)
				.Append(34);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "IsMounted");
		}
		else
		{
			result = fs.Impl.IsMounted(out isMounted, mountName);
		}
		fs.Impl.LogResultErrorMessage(result, "IsMounted");
		Abort.DoAbortUnless(result.IsSuccess());
		return isMounted;
	}

	public static Result ConvertToFsCommonPath(this FileSystemClient fs, U8SpanMutable commonPathBuffer, U8Span path)
	{
		Result value;
		if (commonPathBuffer.IsNull())
		{
			value = ResultFs.NullptrArgument.Value;
			fs.Impl.AbortIfNeeded(value, "ConvertToFsCommonPath");
			return value;
		}
		if (path.IsNull())
		{
			value = ResultFs.NullptrArgument.Value;
			fs.Impl.AbortIfNeeded(value, "ConvertToFsCommonPath");
			return value;
		}
		value = GetMountNameAndSubPath(out var mountName, out var outSubPath, path);
		fs.Impl.AbortIfNeeded(value, "ConvertToFsCommonPath");
		if (value.IsFailure())
		{
			return value.Miss();
		}
		value = fs.Impl.Find(out var fileSystem, new U8Span(global::System.Span<byte>.op_Implicit(mountName.Name)));
		fs.Impl.AbortIfNeeded(value, "ConvertToFsCommonPath");
		if (value.IsFailure())
		{
			return value.Miss();
		}
		value = fileSystem.GetCommonMountName(commonPathBuffer.Value);
		fs.Impl.AbortIfNeeded(value, "ConvertToFsCommonPath");
		if (value.IsFailure())
		{
			return value.Miss();
		}
		int length = StringUtils.GetLength(commonPathBuffer);
		int length2 = StringUtils.GetLength(outSubPath);
		if (length + length2 > commonPathBuffer.Length)
		{
			return ResultFs.TooLongPath.Log();
		}
		StringUtils.Copy(commonPathBuffer.Slice(length), outSubPath);
		return Result.Success;
	}
}
