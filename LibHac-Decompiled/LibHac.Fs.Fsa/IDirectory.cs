using System;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Provides an interface for enumerating the child entries of a directory.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public abstract class IDirectory : global::System.IDisposable
{
	public virtual void Dispose()
	{
	}

	/// <summary>
	/// Retrieves the next entries that this directory contains. Does not search subdirectories.
	/// </summary>
	/// <param name="entriesRead">The number of <see cref="T:LibHac.Fs.DirectoryEntry" />s that
	/// were read into <paramref name="entryBuffer" />.</param>
	/// <param name="entryBuffer">The buffer the entries will be read into.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	/// <remarks>With each call of <see cref="M:LibHac.Fs.Fsa.IDirectory.Read(System.Int64@,System.Span{LibHac.Fs.DirectoryEntry})" />, the <see cref="T:LibHac.Fs.Fsa.IDirectory" /> object will
	/// continue to iterate through all the entries it contains.
	/// Each call will attempt to read as many entries as the buffer can contain.
	/// Once all the entries have been read, all subsequent calls to <see cref="M:LibHac.Fs.Fsa.IDirectory.Read(System.Int64@,System.Span{LibHac.Fs.DirectoryEntry})" /> will
	/// read 0 entries into the buffer.</remarks>
	public Result Read(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		if (entryBuffer.IsEmpty)
		{
			entriesRead = 0L;
			return Result.Success;
		}
		return DoRead(out entriesRead, entryBuffer);
	}

	/// <summary>
	/// Retrieves the number of file system entries that this directory contains. Does not search subdirectories.
	/// </summary>
	/// <param name="entryCount">The number of child entries the directory contains.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result GetEntryCount(out long entryCount)
	{
		return DoGetEntryCount(out entryCount);
	}

	protected abstract Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer);

	protected abstract Result DoGetEntryCount(out long entryCount);
}
