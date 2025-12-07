using System;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.Fs.Impl;

/// <summary>
/// Provides a system for caching reads to one or more file systems.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal abstract class IFileDataCache : global::System.IDisposable
{
	public abstract void Dispose();

	public abstract void Purge(IStorage storage);

	protected abstract Result DoRead(IFile file, out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option, ref FileDataCacheAccessResult cacheAccessResult);

	public Result Read(IFile file, out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option, ref FileDataCacheAccessResult cacheAccessResult)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		if (destination.Length == 0)
		{
			bytesRead = 0L;
			cacheAccessResult.SetFileDataCacheUsed(useFileDataCache: true);
			return Result.Success;
		}
		if (offset < 0)
		{
			return ResultFs.OutOfRange.Log();
		}
		if (destination.Length < 0)
		{
			return ResultFs.OutOfRange.Log();
		}
		if (9223372036854775807L - offset < destination.Length)
		{
			return ResultFs.OutOfRange.Log();
		}
		return DoRead(file, out bytesRead, offset, destination, in option, ref cacheAccessResult);
	}
}
