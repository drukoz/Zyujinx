using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;

namespace LibHac.Fs.Shim;

public static class PathBasedFileDataCacheShim
{
	internal static UniqueLock LockPathBasedFileDataCacheEntries(this FileSystemClientImpl fs)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal static void InvalidatePathBasedFileDataCacheEntries(this FileSystemClientImpl fs, FileSystemAccessor fsAccessor)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal static void InvalidatePathBasedFileDataCacheEntry(this FileSystemClientImpl fs, FileSystemAccessor fsAccessor, [In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal static void InvalidatePathBasedFileDataCacheEntry(this FileSystemClientImpl fs, FileSystemAccessor fsAccessor, in FilePathHash hash, int hashIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal static bool FindPathBasedFileDataCacheEntry(this FileSystemClientImpl fs, out FilePathHash outHash, out int outHashIndex, FileSystemAccessor fsAccessor, [In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal static Result ReadViaPathBasedFileDataCache(this FileSystemClientImpl fs, IFile file, int openMode, FileSystemAccessor fileSystem, in FilePathHash hash, int hashIndex, out long bytesRead, long offset, global::System.Span<byte> buffer, in ReadOption option, ref FileDataCacheAccessResult outCacheAccessResult)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal static Result WriteViaPathBasedFileDataCache(this FileSystemClientImpl fs, IFile file, int openMode, FileSystemAccessor fileSystem, in FilePathHash hash, int hashIndex, long offset, global::System.ReadOnlySpan<byte> buffer, in WriteOption option)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result EnableIndividualFileDataCache(this FileSystemClient fs, U8Span path, global::System.Memory<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void DisableIndividualFileDataCache(this FileSystemClient fs, U8Span path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
