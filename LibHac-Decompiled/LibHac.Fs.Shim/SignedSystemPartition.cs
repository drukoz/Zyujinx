using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for checking if a mounted file system was created from a signed system partition.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class SignedSystemPartition
{
	public static bool IsValidSignedSystemPartitionOnSdCard(this FileSystemClient fs, U8Span path)
	{
		Result result = fs.Impl.FindFileSystem(out var fileSystem2, out var _, path);
		fs.Impl.LogResultErrorMessage(result, "IsValidSignedSystemPartitionOnSdCard");
		Abort.DoAbortUnlessSuccess(result);
		bool isValid2 = false;
		result = Operate(ref isValid2, fileSystem2);
		fs.Impl.LogResultErrorMessage(result, "IsValidSignedSystemPartitionOnSdCard");
		Abort.DoAbortUnlessSuccess(result);
		return isValid2;
		[CompilerGenerated]
		static Result Operate(ref bool isValid, FileSystemAccessor fileSystem)
		{
			Result result2 = fileSystem.QueryEntry(SpanHelpers.AsByteSpan<bool>(ref isValid), global::System.ReadOnlySpan<byte>.Empty, QueryId.IsSignedSystemPartition, new U8Span((global::System.ReadOnlySpan<byte>)new byte[1] { 47 }));
			if (result2.IsFailure())
			{
				if (!ResultFs.UnsupportedOperation.Includes(result2))
				{
					return result2.Miss();
				}
				result2.Catch();
				isValid = false;
			}
			return Result.Success;
		}
	}
}
