using System;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public class AesXtsDirectory : IDirectory
{
	private U8String _path;

	private OpenDirectoryMode _mode;

	private IFileSystem _baseFileSystem;

	private UniqueRef<IDirectory> _baseDirectory;

	public AesXtsDirectory(IFileSystem baseFs, ref UniqueRef<IDirectory> baseDir, U8String path, OpenDirectoryMode mode)
	{
		_baseFileSystem = baseFs;
		_baseDirectory = new UniqueRef<IDirectory>(ref baseDir);
		_mode = mode;
		_path = path;
	}

	public override void Dispose()
	{
		_baseDirectory.Destroy();
		base.Dispose();
	}

	protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		Result result = _baseDirectory.Get.Read(out entriesRead, entryBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		for (int i = 0; i < entriesRead; i++)
		{
			ref DirectoryEntry reference = ref entryBuffer[i];
			if (reference.Type == DirectoryEntryType.File)
			{
				if (((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenDirectoryMode.NoFileSize))
				{
					reference.Size = 0L;
					continue;
				}
				string path = StringUtils.NullTerminatedUtf8ToString(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in reference.Name, 769));
				reference.Size = GetAesXtsFileSize(PathTools.Combine(((object)_path).ToString(), path).ToU8Span());
			}
		}
		return Result.Success;
	}

	protected override Result DoGetEntryCount(out long entryCount)
	{
		return _baseDirectory.Get.GetEntryCount(out entryCount);
	}

	/// <summary>
	/// Reads the size of a NAX0 file from its header. Returns 0 on error.
	/// </summary>
	/// <param name="path"></param>
	/// <returns></returns>
	private long GetAesXtsFileSize(U8Span path)
	{
		try
		{
			using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
			if (_baseFileSystem.OpenFile(ref uniqueRef.Ref, path, OpenMode.Read).IsFailure())
			{
				return 0L;
			}
			uint reference = 0u;
			long reference2 = 0L;
			IFile get = uniqueRef.Get;
			long offset = 32L;
			global::System.Span<byte> destination = SpanHelpers.AsByteSpan<uint>(ref reference);
			ReadOption option = ReadOption.None;
			get.Read(out var bytesRead, offset, destination, in option);
			if (bytesRead != 4 || reference != 811090254)
			{
				return 0L;
			}
			IFile get2 = uniqueRef.Get;
			long offset2 = 72L;
			global::System.Span<byte> destination2 = SpanHelpers.AsByteSpan<long>(ref reference2);
			option = ReadOption.None;
			get2.Read(out bytesRead, offset2, destination2, in option);
			if (bytesRead != 8)
			{
				return 0L;
			}
			return reference2;
		}
		catch (global::System.Exception)
		{
			return 0L;
		}
	}
}
