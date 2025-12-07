using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSystem;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

internal static class Utility
{
	public static bool IsHostFsMountName(global::System.ReadOnlySpan<byte> name)
	{
		return StringUtils.Compare(name, CommonMountNames.HostRootFileSystemMountName) == 0;
	}

	public static Result CreateSubDirectoryFileSystem(ref SharedRef<IFileSystem> outSubDirFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref Path rootPath)
	{
		if (rootPath.IsEmpty())
		{
			outSubDirFileSystem.SetByCopy(ref baseFileSystem);
			return Result.Success;
		}
		using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
		Result result = baseFileSystem.Get.OpenDirectory(ref uniqueRef.Ref, ref rootPath, OpenDirectoryMode.Directory);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		uniqueRef.Reset();
		using SharedRef<SubdirectoryFileSystem> sharedRef = new SharedRef<SubdirectoryFileSystem>(new SubdirectoryFileSystem(ref baseFileSystem));
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInSubDirectoryFileSystemCreatorA.Log();
		}
		result = sharedRef.Get.Initialize(ref rootPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outSubDirFileSystem.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	public static Result WrapSubDirectory(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref Path rootPath, bool createIfMissing)
	{
		if (!createIfMissing)
		{
			DirectoryEntryType entryType;
			Result entryType2 = baseFileSystem.Get.GetEntryType(out entryType, ref rootPath);
			if (entryType2.IsFailure())
			{
				return entryType2;
			}
		}
		Result result = LibHac.FsSystem.Utility.EnsureDirectory(baseFileSystem.Get, ref rootPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return CreateSubDirectoryFileSystem(ref outFileSystem, ref baseFileSystem, ref rootPath);
	}

	public static long ConvertZeroCommitId(in SaveDataExtraData extraData)
	{
		if (extraData.CommitId != 0L)
		{
			return extraData.CommitId;
		}
		global::System.Span<byte> span = stackalloc byte[32];
		Sha256.GenerateSha256Hash(SpanHelpers.AsReadOnlyByteSpan(ref extraData), span);
		return BitConverter.ToInt64(global::System.Span<byte>.op_Implicit(span));
	}

	public static ulong ClearPlatformIdInProgramId(ulong programId)
	{
		return programId & 0xFFFFFFFFFFFFFFuL;
	}
}
