using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public class AesXtsFileSystem : IFileSystem
{
	private IFileSystem _baseFileSystem;

	private SharedRef<IFileSystem> _sharedBaseFileSystem;

	private byte[] _kekSource;

	private byte[] _validationKey;

	[field: CompilerGenerated]
	public int BlockSize
	{
		[CompilerGenerated]
		get;
	}

	public AesXtsFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> fs, byte[] keys, int blockSize)
	{
		_sharedBaseFileSystem = SharedRef<IFileSystem>.CreateCopy(ref fs);
		_baseFileSystem = _sharedBaseFileSystem.Get;
		_kekSource = MemoryExtensions.AsSpan<byte>(keys, 0, 16).ToArray();
		_validationKey = MemoryExtensions.AsSpan<byte>(keys, 16, 16).ToArray();
		BlockSize = blockSize;
	}

	public AesXtsFileSystem(IFileSystem fs, byte[] keys, int blockSize)
	{
		_baseFileSystem = fs;
		_kekSource = MemoryExtensions.AsSpan<byte>(keys, 0, 16).ToArray();
		_validationKey = MemoryExtensions.AsSpan<byte>(keys, 16, 16).ToArray();
		BlockSize = blockSize;
	}

	public override void Dispose()
	{
		_sharedBaseFileSystem.Destroy();
		base.Dispose();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.CreateDirectory(ref path);
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		return CreateFile(ref path, size, option, new byte[32]);
	}

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Tools.FsSystem.AesXtsFile" /> using the provided key.
	/// </summary>
	/// <param name="path">The full path of the file to create.</param>
	/// <param name="size">The initial size of the created file.</param>
	/// <param name="options">Flags to control how the file is created.
	/// Should usually be <see cref="F:LibHac.Fs.Fsa.CreateFileOptions.None" /></param>
	/// <param name="key">The 256-bit key containing a 128-bit data key followed by a 128-bit tweak key.</param>
	public Result CreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions options, byte[] key)
	{
		long size2 = 16384 + Alignment.AlignUp<long>(size, 16uL);
		Result result = _baseFileSystem.CreateFile(ref path, size2, options);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		AesXtsFileHeader aesXtsFileHeader = new AesXtsFileHeader(key, size, ((object)path).ToString(), _kekSource, _validationKey);
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		result = _baseFileSystem.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.Write);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.Write(0L, global::System.ReadOnlySpan<byte>.op_Implicit(aesXtsFileHeader.ToBytes(writeDecryptedKey: false)));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.DeleteDirectory(ref path);
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.DeleteDirectoryRecursively(ref path);
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.CleanDirectoryRecursively(ref path);
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.DeleteFile(ref path);
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
		Result result = _baseFileSystem.OpenDirectory(ref uniqueRef.Ref, ref path, mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outDirectory.Reset(new AesXtsDirectory(_baseFileSystem, ref uniqueRef.Ref, new U8String(path.GetString().ToArray()), mode));
		return Result.Success;
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		Result result = _baseFileSystem.OpenFile(ref uniqueRef.Ref, ref path, mode | OpenMode.Read);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		AesXtsFile value = new AesXtsFile(mode, ref uniqueRef.Ref, new U8String(path.GetString().ToArray()), global::System.ReadOnlySpan<byte>.op_Implicit(_kekSource), global::System.ReadOnlySpan<byte>.op_Implicit(_validationKey), BlockSize);
		outFile.Reset(value);
		return Result.Success;
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Result result = _baseFileSystem.RenameDirectory(ref currentPath, ref newPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		try
		{
			RenameDirectoryImpl(((object)currentPath).ToString(), ((object)newPath).ToString(), doRollback: false);
		}
		catch (global::System.Exception)
		{
			RenameDirectoryImpl(((object)currentPath).ToString(), ((object)newPath).ToString(), doRollback: true);
			_baseFileSystem.RenameDirectory(ref currentPath, ref newPath);
			throw;
		}
		return Result.Success;
	}

	private void RenameDirectoryImpl(string srcDir, string dstDir, bool doRollback)
	{
		global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = this.EnumerateEntries(dstDir, "*").GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				DirectoryEntryEx current = enumerator.Current;
				string text = srcDir + "/" + current.Name;
				string text2 = dstDir + "/" + current.Name;
				if (current.Type == DirectoryEntryType.Directory)
				{
					RenameDirectoryImpl(text, text2, doRollback);
				}
				if (current.Type != DirectoryEntryType.File)
				{
					continue;
				}
				if (doRollback)
				{
					if (TryReadXtsHeader(text2, text2, out var header))
					{
						WriteXtsHeader(header, text2, text);
					}
				}
				else
				{
					AesXtsFileHeader header2 = ReadXtsHeader(text2, text);
					WriteXtsHeader(header2, text2, text2);
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		AesXtsFileHeader header = ReadXtsHeader(((object)currentPath).ToString(), ((object)currentPath).ToString());
		Result result = _baseFileSystem.RenameFile(ref currentPath, ref newPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		try
		{
			WriteXtsHeader(header, ((object)newPath).ToString(), ((object)newPath).ToString());
		}
		catch (global::System.Exception)
		{
			_baseFileSystem.RenameFile(ref newPath, ref currentPath);
			WriteXtsHeader(header, ((object)currentPath).ToString(), ((object)currentPath).ToString());
			throw;
		}
		return Result.Success;
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.GetEntryType(out entryType, ref path);
	}

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.GetFileTimeStampRaw(out timeStamp, ref path);
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.GetFreeSpaceSize(out freeSpace, ref path);
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.GetTotalSpaceSize(out totalSpace, ref path);
	}

	protected override Result DoCommit()
	{
		return _baseFileSystem.Commit();
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		return _baseFileSystem.CommitProvisionally(counter);
	}

	protected override Result DoRollback()
	{
		return _baseFileSystem.Rollback();
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.QueryEntry(outBuffer, inBuffer, queryId, ref path);
	}

	private AesXtsFileHeader ReadXtsHeader(string filePath, string keyPath)
	{
		if (!TryReadXtsHeader(filePath, keyPath, out var header))
		{
			ThrowHelper.ThrowResult(ResultFs.AesXtsFileSystemFileHeaderCorruptedOnRename.Value, "Could not decrypt AES-XTS keys");
		}
		return header;
	}

	private bool TryReadXtsHeader(string filePath, string keyPath, out AesXtsFileHeader header)
	{
		header = null;
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		if (_baseFileSystem.OpenFile(ref uniqueRef.Ref, filePath.ToU8Span(), OpenMode.Read).IsFailure())
		{
			return false;
		}
		header = new AesXtsFileHeader(uniqueRef.Get);
		return header.TryDecryptHeader(keyPath, _kekSource, _validationKey);
	}

	private void WriteXtsHeader(AesXtsFileHeader header, string filePath, string keyPath)
	{
		header.EncryptHeader(keyPath, _kekSource, _validationKey);
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		_baseFileSystem.OpenFile(ref uniqueRef.Ref, filePath.ToU8Span(), OpenMode.ReadWrite);
		IFile get = uniqueRef.Get;
		long offset = 0L;
		global::System.ReadOnlySpan<byte> source = global::System.ReadOnlySpan<byte>.op_Implicit(header.ToBytes(writeDecryptedKey: false));
		WriteOption option = WriteOption.Flush;
		get.Write(offset, source, in option).ThrowIfFailure();
	}
}
