using System;
using LibHac.Common;

namespace LibHac.FsSystem;

/// <summary>
/// <para>Splits read and write requests on an <see cref="T:LibHac.Fs.Fsa.IFile" /> or <see cref="T:LibHac.Fs.IStorage" /> into smaller chunks
/// so the request can be processed by multiple threads simultaneously.</para>
/// <para>This interface exists because of <see cref="T:LibHac.FsSystem.CompressedStorage" /> where it will split requests into
/// chunks that start and end on the boundaries of the compressed blocks.</para> 
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public interface IAsynchronousAccessSplitter : global::System.IDisposable
{
	private static readonly DefaultAsynchronousAccessSplitter DefaultAccessSplitter = new DefaultAsynchronousAccessSplitter();

	static IAsynchronousAccessSplitter GetDefaultAsynchronousAccessSplitter()
	{
		return DefaultAccessSplitter;
	}

	Result QueryNextOffset(out long nextOffset, long startOffset, long endOffset, long accessSize, long alignmentSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out nextOffset);
		if (endOffset - startOffset <= accessSize)
		{
			nextOffset = endOffset;
			return Result.Success;
		}
		long offsetAppropriate;
		Result result = QueryAppropriateOffset(out offsetAppropriate, startOffset, accessSize, alignmentSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		nextOffset = Math.Min(startOffset, offsetAppropriate);
		return Result.Success;
	}

	Result QueryInvocationCount(out long count, long startOffset, long endOffset, long accessSize, long alignmentSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out count);
		long num = 0L;
		long nextOffset = startOffset;
		while (nextOffset < endOffset)
		{
			Result result = QueryNextOffset(out nextOffset, nextOffset, endOffset, accessSize, alignmentSize);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num++;
		}
		count = num;
		return Result.Success;
	}

	Result QueryAppropriateOffset(out long offsetAppropriate, long startOffset, long accessSize, long alignmentSize);
}
