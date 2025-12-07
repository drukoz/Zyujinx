using System;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// The default <see cref="T:LibHac.FsSystem.IAsynchronousAccessSplitter" /> that is used when an <see cref="T:LibHac.Fs.IStorage" />
/// or <see cref="T:LibHac.Fs.Fsa.IFile" /> doesn't need any special logic to split a request into multiple chunks.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class DefaultAsynchronousAccessSplitter : IAsynchronousAccessSplitter, global::System.IDisposable
{
	public void Dispose()
	{
	}

	public Result QueryAppropriateOffset(out long offsetAppropriate, long startOffset, long accessSize, long alignmentSize)
	{
		offsetAppropriate = Alignment.AlignDown<long>(startOffset + accessSize, alignmentSize);
		return Result.Success;
	}

	public Result QueryInvocationCount(out long count, long startOffset, long endOffset, long accessSize, long alignmentSize)
	{
		long num = Alignment.AlignDown<long>(startOffset, alignmentSize);
		count = BitUtil.DivideUp<long>(endOffset - num, accessSize);
		return Result.Success;
	}
}
