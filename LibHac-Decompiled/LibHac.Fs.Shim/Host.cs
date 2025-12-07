using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for mounting file systems from a host computer.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class Host
{
	private class HostCommonMountNameGenerator : ICommonMountNameGenerator, global::System.IDisposable
	{
		private Array769<byte> _path;

		public HostCommonMountNameGenerator(U8Span path)
		{
			StringUtils.Strlcpy(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array769<byte>, byte>(ref _path, 769), path, 769);
		}

		public void Dispose()
		{
		}

		public Result GenerateCommonMountName(global::System.Span<byte> nameBuffer)
		{
			int num = StringUtils.GetLength(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in _path, 769), 769) + 7;
			if (nameBuffer.Length < num)
			{
				return ResultFs.TooLongPath.Log();
			}
			U8StringBuilder sb = new U8StringBuilder(nameBuffer);
			_ = ref sb.Append(HostRootFileSystemPath).Append(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in _path, 769));
			return Result.Success;
		}
	}

	private class HostRootCommonMountNameGenerator : ICommonMountNameGenerator, global::System.IDisposable
	{
		public void Dispose()
		{
		}

		public Result GenerateCommonMountName(global::System.Span<byte> nameBuffer)
		{
			U8StringBuilder sb = new U8StringBuilder(nameBuffer);
			_ = ref sb.Append(HostRootFileSystemPath);
			return Result.Success;
		}
	}

	private const int HostRootFileSystemPathLength = 7;

	/// <summary>"<c>@Host:/</c>"</summary>
	private static global::System.ReadOnlySpan<byte> HostRootFileSystemPath => (global::System.ReadOnlySpan<byte>)new byte[7] { 64, 72, 111, 115, 116, 58, 47 };

	/// <summary>
	/// Opens a host file system via <see cref="T:LibHac.FsSrv.Sf.IFileSystemProxy" />.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="outFileSystem">If successful, the opened host file system.</param>
	/// <param name="path">The path on the host computer to open. e.g. /C:\Windows\System32/</param>
	/// <param name="option">Options for opening the host file system.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private static Result OpenHostFileSystemImpl(FileSystemClient fs, ref UniqueRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path, MountHostOption option)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		try
		{
			if (option.Flags != 0)
			{
				Result result = sharedRef.Get.OpenHostFileSystemWithOption(ref baseFileSystem.Ref, ref path, option);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				Result result2 = sharedRef.Get.OpenHostFileSystem(ref baseFileSystem.Ref, ref path);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
			}
			using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
			if (!uniqueRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInHostA.Log();
			}
			outFileSystem.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	/// <summary>
	/// Verifies parameters and opens a host file system.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="outFileSystem">If successful, the opened host file system.</param>
	/// <param name="mountName">The mount name to be verified.</param>
	/// <param name="path">The path on the host computer to open. e.g. C:\Windows\System32</param>
	/// <param name="option">Options for opening the host file system.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private unsafe static Result OpenHostFileSystem(FileSystemClient fs, ref UniqueRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, U8Span mountName, U8Span path, MountHostOption option)
	{
		if (WindowsPath.IsWindowsDrive(mountName))
		{
			return ResultFs.InvalidMountName.Log();
		}
		if (fs.Impl.IsUsedReservedMountName(mountName))
		{
			return ResultFs.InvalidMountName.Log();
		}
		Result result = PathUtility.ConvertToFspPath(out var fspPath, path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (*(byte*)fspPath.Str[0] == 0)
		{
			SpanHelpers.AsByteSpan(ref fspPath)[0] = 46;
			SpanHelpers.AsByteSpan(ref fspPath)[1] = 0;
		}
		using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFileSystem>);
		result = OpenHostFileSystemImpl(fs, ref uniqueRef.Ref, ref fspPath, option);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outFileSystem.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	/// <summary>
	/// Creates a <see cref="T:LibHac.Fs.Shim.Host.HostCommonMountNameGenerator" /> based on the <paramref name="mountName" /> and
	/// <paramref name="path" />, and verifies the <paramref name="mountName" />.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="outMountNameGenerator">If successful, the created <see cref="T:LibHac.Fs.Fsa.ICommonMountNameGenerator" />.</param>
	/// <param name="mountName">The mount name at which the file system will be mounted.</param>
	/// <param name="path">The path that will be opened on the host computer. e.g. C:\Windows\System32</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private static Result PreMountHost(FileSystemClient fs, ref UniqueRef<HostCommonMountNameGenerator> outMountNameGenerator, U8Span mountName, U8Span path)
	{
		Result result = fs.Impl.CheckMountName(mountName);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outMountNameGenerator.Reset(new HostCommonMountNameGenerator(path));
		if (!outMountNameGenerator.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInHostB.Log();
		}
		return Result.Success;
	}

	/// <summary>
	/// Mounts a directory on a host Windows computer at the specified mount point.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="mountName">The mount name at which the file system will be mounted.</param>
	/// <param name="path">The path on the host computer to mount. e.g. C:\Windows\System32</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public static Result MountHost(this FileSystemClient fs, U8Span mountName, U8Span path)
	{
		global::System.Span<byte> span = stackalloc byte[768];
		using (UniqueRef<HostCommonMountNameGenerator> uniqueRef = default(UniqueRef<HostCommonMountNameGenerator>))
		{
			Result result;
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick = fs.Hos.Os.GetSystemTick();
				result = PreMountHost(fs, ref uniqueRef.Ref, mountName, path);
				Tick systemTick2 = fs.Hos.Os.GetSystemTick();
				U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
				_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
					.Append(AccessLogStrings.LogRootPath)
					.Append(path)
					.Append(AccessLogStrings.LogQuote);
				span = sb.Buffer;
				fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHost");
			}
			else
			{
				result = PreMountHost(fs, ref uniqueRef.Ref, mountName, path);
			}
			fs.Impl.AbortIfNeeded(result, "MountHost");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef2 = default(UniqueRef<LibHac.Fs.Fsa.IFileSystem>);
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick3 = fs.Hos.Os.GetSystemTick();
				result = OpenHostFileSystem(fs, ref uniqueRef2.Ref, mountName, path, MountHostOption.None);
				Tick systemTick4 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHost");
			}
			else
			{
				result = OpenHostFileSystem(fs, ref uniqueRef2.Ref, mountName, path, MountHostOption.None);
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick5 = fs.Hos.Os.GetSystemTick();
				result = PostMount(fs, mountName, ref uniqueRef2.Ref, ref uniqueRef.Ref);
				Tick systemTick6 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLog(result, systemTick5, systemTick6, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHost");
			}
			else
			{
				result = PostMount(fs, mountName, ref uniqueRef2.Ref, ref uniqueRef.Ref);
			}
			fs.Impl.AbortIfNeeded(result, "MountHost");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
			}
			return Result.Success;
		}
		[CompilerGenerated]
		static Result PostMount(FileSystemClient fs, U8Span mountName, ref UniqueRef<LibHac.Fs.Fsa.IFileSystem> fileSystem, ref UniqueRef<HostCommonMountNameGenerator> mountNameGenerator)
		{
			using UniqueRef<ICommonMountNameGenerator> uniqueRef3 = UniqueRef<ICommonMountNameGenerator>.Create(ref mountNameGenerator);
			Result result2 = fs.Register(mountName, ref fileSystem, ref uniqueRef3.Ref);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
	}

	/// <summary>
	/// Mounts a directory on a host Windows computer at the specified mount point.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="mountName">The mount name at which the file system will be mounted.</param>
	/// <param name="path">The path on the host computer to mount. e.g. C:\Windows\System32</param>
	/// <param name="option">Options for mounting the host file system.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public static Result MountHost(this FileSystemClient fs, U8Span mountName, U8Span path, MountHostOption option)
	{
		global::System.Span<byte> span = stackalloc byte[768];
		using (UniqueRef<HostCommonMountNameGenerator> uniqueRef = default(UniqueRef<HostCommonMountNameGenerator>))
		{
			Result result;
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick = fs.Hos.Os.GetSystemTick();
				result = PreMountHost(fs, ref uniqueRef.Ref, mountName, path);
				Tick systemTick2 = fs.Hos.Os.GetSystemTick();
				IdString idString = default(IdString);
				U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
				_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
					.Append(AccessLogStrings.LogRootPath)
					.Append(path)
					.Append(AccessLogStrings.LogQuote)
					.Append(AccessLogStrings.LogMountHostOption)
					.Append(idString.ToString(option));
				span = sb.Buffer;
				fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHost");
			}
			else
			{
				result = PreMountHost(fs, ref uniqueRef.Ref, mountName, path);
			}
			fs.Impl.AbortIfNeeded(result, "MountHost");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef2 = default(UniqueRef<LibHac.Fs.Fsa.IFileSystem>);
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick3 = fs.Hos.Os.GetSystemTick();
				result = OpenHostFileSystem(fs, ref uniqueRef2.Ref, mountName, path, option);
				Tick systemTick4 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHost");
			}
			else
			{
				result = OpenHostFileSystem(fs, ref uniqueRef2.Ref, mountName, path, option);
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick5 = fs.Hos.Os.GetSystemTick();
				result = PostMount(fs, mountName, ref uniqueRef2.Ref, ref uniqueRef.Ref);
				Tick systemTick6 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLog(result, systemTick5, systemTick6, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHost");
			}
			else
			{
				result = PostMount(fs, mountName, ref uniqueRef2.Ref, ref uniqueRef.Ref);
			}
			fs.Impl.AbortIfNeeded(result, "MountHost");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
			}
			return Result.Success;
		}
		[CompilerGenerated]
		static Result PostMount(FileSystemClient fs, U8Span mountName, ref UniqueRef<LibHac.Fs.Fsa.IFileSystem> fileSystem, ref UniqueRef<HostCommonMountNameGenerator> mountNameGenerator)
		{
			using UniqueRef<ICommonMountNameGenerator> uniqueRef3 = UniqueRef<ICommonMountNameGenerator>.Create(ref mountNameGenerator);
			Result result2 = fs.Register(mountName, ref fileSystem, ref uniqueRef3.Ref);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
	}

	/// <summary>
	/// Mounts the C:\ drive of a host Windows computer at @Host:/
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public static Result MountHostRoot(this FileSystemClient fs)
	{
		global::System.Span<byte> span = stackalloc byte[48];
		using (UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFileSystem>))
		{
			FspPath.CreateEmpty(out var fspPath);
			Result result;
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick = fs.Hos.Os.GetSystemTick();
				result = OpenHostFileSystemImpl(fs, ref uniqueRef.Ref, ref fspPath, MountHostOption.None);
				Tick systemTick2 = fs.Hos.Os.GetSystemTick();
				U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
				_ = ref sb.Append(AccessLogStrings.LogName).Append(CommonMountNames.HostRootFileSystemMountName).Append(AccessLogStrings.LogQuote);
				span = sb.Buffer;
				fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHostRoot");
			}
			else
			{
				result = OpenHostFileSystemImpl(fs, ref uniqueRef.Ref, ref fspPath, MountHostOption.None);
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick3 = fs.Hos.Os.GetSystemTick();
				result = PostMount(fs, ref uniqueRef.Ref);
				Tick systemTick4 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHostRoot");
			}
			else
			{
				result = PostMount(fs, ref uniqueRef.Ref);
			}
			fs.Impl.AbortIfNeeded(result, "MountHostRoot");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				fs.Impl.EnableFileSystemAccessorAccessLog(new U8Span(CommonMountNames.HostRootFileSystemMountName));
			}
			return Result.Success;
		}
		[CompilerGenerated]
		static Result PostMount(FileSystemClient fs, ref UniqueRef<LibHac.Fs.Fsa.IFileSystem> fileSystem)
		{
			using UniqueRef<ICommonMountNameGenerator> uniqueRef2 = new UniqueRef<ICommonMountNameGenerator>(new HostRootCommonMountNameGenerator());
			if (!uniqueRef2.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInHostC.Log();
			}
			Result result2 = fs.Register(new U8Span(CommonMountNames.HostRootFileSystemMountName), ref fileSystem, ref uniqueRef2.Ref);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
	}

	/// <summary>
	/// Mounts the C:\ drive of a host Windows computer at @Host:/
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="option">Options for mounting the host file system.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public static Result MountHostRoot(this FileSystemClient fs, MountHostOption option)
	{
		global::System.Span<byte> span = stackalloc byte[96];
		using (UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFileSystem>))
		{
			FspPath.CreateEmpty(out var fspPath);
			Result result;
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick = fs.Hos.Os.GetSystemTick();
				result = OpenHostFileSystemImpl(fs, ref uniqueRef.Ref, ref fspPath, option);
				Tick systemTick2 = fs.Hos.Os.GetSystemTick();
				IdString idString = default(IdString);
				U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
				_ = ref sb.Append(AccessLogStrings.LogName).Append(CommonMountNames.HostRootFileSystemMountName).Append(AccessLogStrings.LogQuote)
					.Append(AccessLogStrings.LogMountHostOption)
					.Append(idString.ToString(option));
				span = sb.Buffer;
				fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHostRoot");
			}
			else
			{
				result = OpenHostFileSystemImpl(fs, ref uniqueRef.Ref, ref fspPath, option);
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick3 = fs.Hos.Os.GetSystemTick();
				result = PostMount(fs, ref uniqueRef.Ref);
				Tick systemTick4 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountHostRoot");
			}
			else
			{
				result = PostMount(fs, ref uniqueRef.Ref);
			}
			fs.Impl.AbortIfNeeded(result, "MountHostRoot");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				fs.Impl.EnableFileSystemAccessorAccessLog(new U8Span(CommonMountNames.HostRootFileSystemMountName));
			}
			return Result.Success;
		}
		[CompilerGenerated]
		static Result PostMount(FileSystemClient fs, ref UniqueRef<LibHac.Fs.Fsa.IFileSystem> fileSystem)
		{
			using UniqueRef<ICommonMountNameGenerator> uniqueRef2 = new UniqueRef<ICommonMountNameGenerator>(new HostRootCommonMountNameGenerator());
			if (!uniqueRef2.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInHostC.Log();
			}
			Result result2 = fs.Register(new U8Span(CommonMountNames.HostRootFileSystemMountName), ref fileSystem, ref uniqueRef2.Ref);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
	}

	/// <summary>
	/// Unmounts the file system at @Host:/
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	public static void UnmountHostRoot(this FileSystemClient fs)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		U8Span value = new U8Span(CommonMountNames.HostRootFileSystemMountName);
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledFileSystemAccessorAccessLog(value))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.Unmount(value);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(value).Append(34);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "UnmountHostRoot");
		}
		else
		{
			result = fs.Impl.Unmount(value);
		}
		fs.Impl.LogResultErrorMessage(result, "UnmountHostRoot");
		Abort.DoAbortUnless(result.IsSuccess());
	}
}
