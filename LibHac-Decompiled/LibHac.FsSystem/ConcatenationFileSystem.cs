using System;
using System.Buffers;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> that stores large files as smaller, separate sub-files.
/// </summary>
/// <remarks>
/// <para>This filesystem is mainly used to allow storing large files on filesystems that have low
/// limits on file size such as FAT filesystems. The underlying base filesystem must have
/// support for the "Archive" file attribute found in FAT or NTFS filesystems.
/// </para> 
/// <para>A <see cref="T:LibHac.FsSystem.ConcatenationFileSystem" /> may contain both standard files or Concatenation files.
/// If a directory has the archive attribute set, its contents will be concatenated and treated
/// as a single file. These internal files must follow the naming scheme "00", "01", "02", ...
/// Each internal file except the final one must have the internal file size that was specified
/// at the creation of the <see cref="T:LibHac.FsSystem.ConcatenationFileSystem" />.
/// </para>
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para>
/// </remarks>
public class ConcatenationFileSystem : IFileSystem
{
	private class ConcatenationFile : IFile
	{
		private delegate Result OperateRangeTask(IFile file, long offset, long size, ref OperateRangeClosure closure);

		[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
		[CompilerFeatureRequired("RefStructs")]
		private ref struct OperateRangeClosure
		{
			public global::System.ReadOnlySpan<byte> InBuffer;

			public OperationId OperationId;

			public QueryRangeInfo InfoMerged;
		}

		private OpenMode _mode;

		private List<IFile> _fileArray;

		private long _internalFileSize;

		private IFileSystem _baseFileSystem;

		private Path.Stored _path;

		public ConcatenationFile(OpenMode mode, ref List<IFile> internalFiles, long internalFileSize, IFileSystem baseFileSystem)
		{
			_mode = mode;
			_fileArray = Shared.Move(ref internalFiles);
			_internalFileSize = internalFileSize;
			_baseFileSystem = baseFileSystem;
			_path = new Path.Stored();
		}

		public override void Dispose()
		{
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			_path.Dispose();
			Enumerator<IFile> enumerator = _fileArray.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					enumerator.Current?.Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
			_fileArray.Clear();
			base.Dispose();
		}

		public Result Initialize([In][RequiresLocation] ref Path path)
		{
			return _path.Initialize(ref path).Ret();
		}

		private int GetInternalFileIndex(long offset)
		{
			return (int)(offset / _internalFileSize);
		}

		private int GetInternalFileCount(long size)
		{
			if (size == 0L)
			{
				return 1;
			}
			return (int)BitUtil.DivideUp<long>(size, _internalFileSize);
		}

		private long GetInternalFileSize(long offset, int tailIndex)
		{
			int internalFileIndex = GetInternalFileIndex(offset);
			if (tailIndex < internalFileIndex)
			{
				return _internalFileSize;
			}
			return offset % _internalFileSize;
		}

		protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
		{
			UnsafeHelpers.SkipParamInit<long>(out bytesRead);
			long num = offset;
			Result result = DryRead(out var outReadSize, offset, destination.Length, in option, _mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			int num2 = 0;
			while (outReadSize > 0)
			{
				int internalFileIndex = GetInternalFileIndex(num);
				long num3 = _internalFileSize - GetInternalFileSize(num, internalFileIndex);
				long offset2 = num - _internalFileSize * internalFileIndex;
				int num4 = (int)Math.Min(outReadSize, num3);
				result = _fileArray[internalFileIndex].Read(out var bytesRead2, offset2, destination.Slice(num2, num4), in option);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outReadSize -= bytesRead2;
				num2 += (int)bytesRead2;
				num += bytesRead2;
				if (bytesRead2 < num4)
				{
					break;
				}
			}
			bytesRead = num2;
			return Result.Success;
		}

		protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
		{
			Result result = DryWrite(out var needsAppend, offset, source.Length, in option, _mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (source.Length > 0 && needsAppend)
			{
				result = SetSize(offset + source.Length);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			int num = source.Length;
			int num2 = 0;
			long num3 = offset;
			WriteOption option2 = new WriteOption(option.Flags & ~WriteOptionFlag.Flush);
			while (num > 0)
			{
				int internalFileIndex = GetInternalFileIndex(num3);
				long num4 = _internalFileSize - GetInternalFileSize(num3, internalFileIndex);
				long offset2 = num3 - _internalFileSize * internalFileIndex;
				int num5 = (int)Math.Min((long)num, num4);
				result = _fileArray[internalFileIndex].Write(offset2, source.Slice(num2, num5), in option2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				num -= num5;
				num2 += num5;
				num3 += num5;
			}
			if (option.HasFlushFlag())
			{
				result = Flush();
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			return Result.Success;
		}

		protected override Result DoFlush()
		{
			if (!((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenMode.Write))
			{
				return Result.Success;
			}
			for (int i = 0; i < _fileArray.Count; i++)
			{
				Result result = _fileArray[i].Flush();
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			return Result.Success;
		}

		protected override Result DoSetSize(long size)
		{
			Result result = DrySetSize(size, _mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = GetSize(out var size2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (size2 == size)
			{
				return Result.Success;
			}
			int num = GetInternalFileCount(size2) - 1;
			int num2 = GetInternalFileCount(size) - 1;
			Path path = new Path();
			try
			{
				result = path.Initialize(ref _path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (size > size2)
				{
					result = _fileArray[num].SetSize(GetInternalFileSize(size, num));
					if (result.IsFailure())
					{
						return result.Miss();
					}
					for (int i = num + 1; i <= num2; i++)
					{
						result = AppendInternalFilePath(ref path.Ref(), i);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						result = _baseFileSystem.CreateFile(ref path, GetInternalFileSize(size, i), CreateFileOptions.None);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
						result = _baseFileSystem.OpenFile(ref uniqueRef.Ref, ref path, _mode);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						_fileArray.Add(uniqueRef.Release());
						result = path.RemoveChild();
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
				}
				else
				{
					for (int num3 = num; num3 > num2; num3--)
					{
						_fileArray[num3].Dispose();
						_fileArray.RemoveAt(num3);
						result = AppendInternalFilePath(ref path.Ref(), num3);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						result = _baseFileSystem.DeleteFile(ref path);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						result = path.RemoveChild();
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					result = _fileArray[num2].SetSize(GetInternalFileSize(size, num2));
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}

		protected override Result DoGetSize(out long size)
		{
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			UnsafeHelpers.SkipParamInit<long>(out size);
			long num = 0L;
			Enumerator<IFile> enumerator = _fileArray.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					long size2;
					Result size3 = enumerator.Current.GetSize(out size2);
					if (size3.IsFailure())
					{
						return size3.Miss();
					}
					num += size2;
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
			size = num;
			return Result.Success;
		}

		protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
		{
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			switch (operationId)
			{
			case OperationId.InvalidateCache:
			{
				if (!((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenMode.Read))
				{
					return ResultFs.ReadUnpermitted.Log();
				}
				Enumerator<IFile> enumerator = _fileArray.GetEnumerator();
				try
				{
					while (enumerator.MoveNext())
					{
						Result result2 = enumerator.Current.OperateRange(operationId, 0L, 9223372036854775807L);
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
					}
				}
				finally
				{
					((global::System.IDisposable)enumerator).Dispose();
				}
				return Result.Success;
			}
			case OperationId.QueryRange:
			{
				if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
				{
					return ResultFs.InvalidSize.Log();
				}
				OperateRangeClosure closure2 = default(OperateRangeClosure);
				closure2.InBuffer = inBuffer;
				closure2.OperationId = operationId;
				closure2.InfoMerged.Clear();
				Result result = DoOperateRangeImpl(offset, size, QueryRangeImpl, ref closure2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				SpanHelpers.AsByteSpan(ref closure2.InfoMerged).CopyTo(outBuffer);
				return Result.Success;
			}
			default:
				return ResultFs.UnsupportedOperateRangeForConcatenationFile.Log();
			}
			[CompilerGenerated]
			static Result QueryRangeImpl(IFile file, long offset, long size, ref OperateRangeClosure closure)
			{
				QueryRangeInfo reference = default(QueryRangeInfo);
				global::System.Runtime.CompilerServices.Unsafe.SkipInit<QueryRangeInfo>(ref reference);
				Result result3 = file.OperateRange(SpanHelpers.AsByteSpan(ref reference), closure.OperationId, offset, size, closure.InBuffer);
				if (result3.IsFailure())
				{
					return result3.Miss();
				}
				closure.InfoMerged.Merge(in reference);
				return Result.Success;
			}
		}

		private Result DoOperateRangeImpl(long offset, long size, OperateRangeTask func, ref OperateRangeClosure closure)
		{
			if (offset < 0)
			{
				return ResultFs.OutOfRange.Log();
			}
			Result size3 = GetSize(out var size2);
			if (size3.IsFailure())
			{
				return size3.Miss();
			}
			if (offset > size2)
			{
				return ResultFs.OutOfRange.Log();
			}
			long num = offset;
			long num2 = size2 - offset;
			long num3 = Math.Min(size, num2);
			while (num3 > 0)
			{
				int internalFileIndex = GetInternalFileIndex(num);
				long num4 = _internalFileSize - GetInternalFileSize(num, internalFileIndex);
				long offset2 = num - _internalFileSize * internalFileIndex;
				long num5 = Math.Min(num3, num4);
				size3 = func(_fileArray[internalFileIndex], offset2, num5, ref closure);
				if (size3.IsFailure())
				{
					return size3.Miss();
				}
				num3 -= num5;
				num += num5;
			}
			return Result.Success;
		}
	}

	private class ConcatenationDirectory : IDirectory
	{
		private OpenDirectoryMode _mode;

		private UniqueRef<IDirectory> _baseDirectory;

		private Path.Stored _path;

		private IFileSystem _baseFileSystem;

		private ConcatenationFileSystem _concatenationFileSystem;

		public ConcatenationDirectory(OpenDirectoryMode mode, ref UniqueRef<IDirectory> baseDirectory, ConcatenationFileSystem concatFileSystem, IFileSystem baseFileSystem)
		{
			_mode = mode;
			_baseDirectory = new UniqueRef<IDirectory>(ref baseDirectory);
			_path = new Path.Stored();
			_baseFileSystem = baseFileSystem;
			_concatenationFileSystem = concatFileSystem;
		}

		public override void Dispose()
		{
			_path.Dispose();
			_baseDirectory.Destroy();
			base.Dispose();
		}

		public Result Initialize([In][RequiresLocation] ref Path path)
		{
			return _path.Initialize(ref path).Ret();
		}

		protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
		{
			UnsafeHelpers.SkipParamInit<long>(out entriesRead);
			DirectoryEntry reference = default(DirectoryEntry);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<DirectoryEntry>(ref reference);
			int num = 0;
			while (num < entryBuffer.Length)
			{
				Result result = _baseDirectory.Get.Read(out var entriesRead2, SpanHelpers.AsSpan(ref reference));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (entriesRead2 == 0L)
				{
					break;
				}
				if (!IsReadTarget(ref reference))
				{
					continue;
				}
				if (IsConcatenationFileAttribute(reference.Attributes))
				{
					reference.Type = DirectoryEntryType.File;
					if (!((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenDirectoryMode.NoFileSize))
					{
						Path path = new Path();
						try
						{
							result = path.Initialize(ref _path);
							if (result.IsFailure())
							{
								return result.Miss();
							}
							result = path.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in reference.Name, 769));
							if (result.IsFailure())
							{
								return result.Miss();
							}
							result = _concatenationFileSystem.GetFileSize(out reference.Size, ref path);
							if (result.IsFailure())
							{
								return result.Miss();
							}
						}
						finally
						{
							path.Dispose();
						}
					}
				}
				reference.Attributes = NxFileAttributes.None;
				entryBuffer[num++] = reference;
			}
			entriesRead = num;
			return Result.Success;
		}

		protected override Result DoGetEntryCount(out long entryCount)
		{
			UnsafeHelpers.SkipParamInit<long>(out entryCount);
			DirectoryEntry reference = default(DirectoryEntry);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<DirectoryEntry>(ref reference);
			using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
			Path path = _path.DangerousGetPath();
			try
			{
				Result result = _baseFileSystem.OpenDirectory(ref uniqueRef.Ref, ref path, OpenDirectoryMode.NoFileSize | OpenDirectoryMode.All);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				long num = 0L;
				while (true)
				{
					uniqueRef.Get.Read(out var entriesRead, SpanHelpers.AsSpan(ref reference));
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (entriesRead == 0L)
					{
						break;
					}
					if (IsReadTarget(ref reference))
					{
						num++;
					}
				}
				entryCount = num;
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}

		private bool IsReadTarget([In][RequiresLocation] ref DirectoryEntry entry)
		{
			bool flag = IsConcatenationFileAttribute(entry.Attributes);
			if (!((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenDirectoryMode.File) || !(entry.Type == DirectoryEntryType.File || flag))
			{
				if (((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenDirectoryMode.Directory) && entry.Type == DirectoryEntryType.Directory)
				{
					return !flag;
				}
				return false;
			}
			return true;
		}
	}

	public const uint DefaultInternalFileSize = 4294901760u;

	private UniqueRef<IAttributeFileSystem> _baseFileSystem;

	private long _internalFileSize;

	private SdkMutexType _mutex;

	private static global::System.ReadOnlySpan<byte> RootPath => (global::System.ReadOnlySpan<byte>)new byte[1] { 47 };

	/// <summary>
	/// Initializes a new <see cref="T:LibHac.FsSystem.ConcatenationFileSystem" /> with an internal file size of <see cref="F:LibHac.FsSystem.ConcatenationFileSystem.DefaultInternalFileSize" />.
	/// </summary>
	/// <param name="baseFileSystem">The base <see cref="T:LibHac.Fs.Fsa.IAttributeFileSystem" /> for the
	/// new <see cref="T:LibHac.FsSystem.ConcatenationFileSystem" />.</param>
	public ConcatenationFileSystem(ref UniqueRef<IAttributeFileSystem> baseFileSystem)
		: this(ref baseFileSystem, 4294901760L)
	{
	}

	/// <summary>
	/// Initializes a new <see cref="T:LibHac.FsSystem.ConcatenationFileSystem" />.
	/// </summary>
	/// <param name="baseFileSystem">The base <see cref="T:LibHac.Fs.Fsa.IAttributeFileSystem" /> for the
	/// new <see cref="T:LibHac.FsSystem.ConcatenationFileSystem" />.</param>
	/// <param name="internalFileSize">The size of each internal file. Once a file exceeds this size, a new internal file will be created</param>
	public ConcatenationFileSystem(ref UniqueRef<IAttributeFileSystem> baseFileSystem, long internalFileSize)
	{
		_baseFileSystem = new UniqueRef<IAttributeFileSystem>(ref baseFileSystem);
		_internalFileSize = internalFileSize;
		_mutex = new SdkMutexType();
	}

	public override void Dispose()
	{
		_baseFileSystem.Destroy();
		base.Dispose();
	}

	/// <summary>
	/// Appends the two-digit-padded <paramref name="index" /> to the given <see cref="T:LibHac.Fs.Path" />.
	/// </summary>
	/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> to be modified.</param>
	/// <param name="index">The index to append to the <see cref="T:LibHac.Fs.Path" />.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.</returns>
	private static Result AppendInternalFilePath(ref Path path, int index)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		Array3<byte> buffer = default(Array3<byte>);
		int num = default(int);
		Utf8Formatter.TryFormat(index, _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<byte>, byte>(ref buffer, 3), ref num, new StandardFormat('d', (byte)2));
		return path.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<byte>, byte>(in buffer, 3)).Ret();
	}

	private static Result GenerateInternalFilePath(ref Path outPath, int index, [In][RequiresLocation] ref Path basePath)
	{
		Result result = outPath.Initialize(ref basePath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return AppendInternalFilePath(ref outPath, index).Ret();
	}

	private static Result GenerateParentPath(ref Path outParentPath, [In][RequiresLocation] ref Path path)
	{
		if (path == RootPath)
		{
			return ResultFs.PathNotFound.Log();
		}
		Result result = outParentPath.Initialize(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return outParentPath.RemoveChild().Ret();
	}

	private static bool IsConcatenationFileAttribute(NxFileAttributes attribute)
	{
		return ((global::System.Enum)attribute).HasFlag((global::System.Enum)(NxFileAttributes.Directory | NxFileAttributes.Archive));
	}

	private bool IsConcatenationFile([In][RequiresLocation] ref Path path)
	{
		if (_baseFileSystem.Get.GetFileAttributes(out var attributes, ref path).IsFailure())
		{
			return false;
		}
		return IsConcatenationFileAttribute(attributes);
	}

	private Result GetInternalFileCount(out int count, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<int>(out count);
		Path path2 = new Path();
		try
		{
			Result result = path2.Initialize(ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			int num = 0;
			while (true)
			{
				result = AppendInternalFilePath(ref path2.Ref(), num);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _baseFileSystem.Get.GetEntryType(out var _, ref path2);
				if (result.IsFailure())
				{
					if (ResultFs.PathNotFound.Includes(result))
					{
						result.Catch();
						count = num;
						result.Handle();
						return Result.Success;
					}
					return result.Miss();
				}
				result = path2.RemoveChild();
				if (result.IsFailure())
				{
					break;
				}
				num++;
			}
			return result.Miss();
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			if (IsConcatenationFile(ref path))
			{
				entryType = DirectoryEntryType.File;
				return Result.Success;
			}
			return _baseFileSystem.Get.GetEntryType(out entryType, ref path).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return _baseFileSystem.Get.GetFreeSpaceSize(out freeSpace, ref path).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return _baseFileSystem.Get.GetTotalSpaceSize(out totalSpace, ref path).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return _baseFileSystem.Get.GetFileTimeStampRaw(out timeStamp, ref path).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoFlush()
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return _baseFileSystem.Get.Flush().Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		Result result;
		try
		{
			if (!IsConcatenationFile(ref path))
			{
				result = _baseFileSystem.Get.OpenFile(ref outFile, ref path, mode);
				result = result.Ret();
			}
			else
			{
				Result internalFileCount = GetInternalFileCount(out var count, ref path);
				if (internalFileCount.IsFailure())
				{
					result = internalFileCount.Miss();
				}
				else if (count <= 0)
				{
					result = ResultFs.ConcatenationFsInvalidInternalFileCount.Log();
				}
				else
				{
					List<IFile> internalFiles = new List<IFile>(count);
					Path path2 = new Path();
					try
					{
						path2.Initialize(ref path);
						if (internalFileCount.IsFailure())
						{
							result = internalFileCount.Miss();
						}
						else
						{
							try
							{
								int num = 0;
								while (true)
								{
									if (num < count)
									{
										internalFileCount = AppendInternalFilePath(ref path2.Ref(), num);
										if (internalFileCount.IsFailure())
										{
											result = internalFileCount.Miss();
											break;
										}
										using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
										internalFileCount = _baseFileSystem.Get.OpenFile(ref uniqueRef.Ref, ref path2, mode);
										if (internalFileCount.IsFailure())
										{
											result = internalFileCount.Miss();
											break;
										}
										internalFiles.Add(uniqueRef.Release());
										internalFileCount = path2.RemoveChild();
										if (internalFileCount.IsFailure())
										{
											result = internalFileCount.Miss();
											break;
										}
										goto IL_0147;
									}
									using (UniqueRef<ConcatenationFile> uniqueRef2 = new UniqueRef<ConcatenationFile>(new ConcatenationFile(mode, ref internalFiles, _internalFileSize, _baseFileSystem.Get)))
									{
										internalFileCount = uniqueRef2.Get.Initialize(ref path);
										if (internalFileCount.IsFailure())
										{
											result = internalFileCount.Miss();
											break;
										}
										outFile.Set(ref uniqueRef2.Ref);
										result = Result.Success;
									}
									break;
									IL_0147:
									num++;
								}
							}
							finally
							{
								if (internalFiles != null)
								{
									Enumerator<IFile> enumerator = internalFiles.GetEnumerator();
									try
									{
										while (enumerator.MoveNext())
										{
											enumerator.Current?.Dispose();
										}
									}
									finally
									{
										((global::System.IDisposable)enumerator).Dispose();
									}
								}
							}
						}
					}
					finally
					{
						path2.Dispose();
					}
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		return result;
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			if (IsConcatenationFile(ref path))
			{
				return ResultFs.PathNotFound.Log();
			}
			using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
			Result result = _baseFileSystem.Get.OpenDirectory(ref uniqueRef.Ref, ref path, OpenDirectoryMode.All);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<ConcatenationDirectory> uniqueRef2 = new UniqueRef<ConcatenationDirectory>(new ConcatenationDirectory(mode, ref uniqueRef.Ref, this, _baseFileSystem.Get));
			result = uniqueRef2.Get.Initialize(ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outDirectory.Set(ref uniqueRef2.Ref);
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		Result result;
		try
		{
			CreateFileOptions option2 = option & ~CreateFileOptions.CreateConcatenationFile;
			if (!((global::System.Enum)option).HasFlag((global::System.Enum)CreateFileOptions.CreateConcatenationFile))
			{
				result = _baseFileSystem.Get.CreateFile(ref path, size, option2);
				result = result.Ret();
			}
			else
			{
				Path path2 = new Path();
				try
				{
					Result result2 = GenerateParentPath(ref path2.Ref(), ref path);
					if (result2.IsFailure())
					{
						result = result2.Miss();
					}
					else if (IsConcatenationFile(ref path2))
					{
						result = ResultFs.PathNotFound.Log();
					}
					else
					{
						result2 = _baseFileSystem.Get.CreateDirectory(ref path, NxFileAttributes.Archive);
						if (result2.IsFailure())
						{
							result = result2.Miss();
						}
						else if (size == 0L)
						{
							Path path3 = new Path();
							try
							{
								result2 = GenerateInternalFilePath(ref path3.Ref(), 0, ref path);
								if (result2.IsFailure())
								{
									result = result2.Miss();
								}
								else
								{
									result2 = _baseFileSystem.Get.CreateFile(ref path3, 0L, option2);
									result = ((!result2.IsFailure()) ? Result.Success : result2.Miss());
								}
							}
							finally
							{
								path3.Dispose();
							}
						}
						else
						{
							long num = size;
							Path path4 = new Path();
							try
							{
								path4.Initialize(ref path);
								if (result2.IsFailure())
								{
									result = result2.Miss();
								}
								else
								{
									int num2 = 0;
									while (true)
									{
										if (num > 0)
										{
											result2 = AppendInternalFilePath(ref path4.Ref(), num2);
											if (result2.IsFailure())
											{
												result = result2.Miss();
												break;
											}
											long num3 = Math.Min(num, _internalFileSize);
											Result result3 = _baseFileSystem.Get.CreateFile(ref path4, num3, option2);
											if (result3.IsFailure())
											{
												result3.Catch();
												int num4 = num2 - 1;
												while (true)
												{
													if (num4 >= 0)
													{
														result2 = GenerateInternalFilePath(ref path4.Ref(), num4, ref path);
														if (result2.IsFailure())
														{
															result3.Handle();
															result = result2.Miss();
															break;
														}
														if (!_baseFileSystem.Get.DeleteFile(ref path4).IsFailure())
														{
															num4--;
															continue;
														}
													}
													_baseFileSystem.Get.DeleteDirectoryRecursively(ref path).IgnoreResult();
													result = result3.Rethrow();
													break;
												}
												break;
											}
											result2 = path4.RemoveChild();
											if (result2.IsFailure())
											{
												result = result2.Miss();
												break;
											}
											num -= num3;
											num2++;
											continue;
										}
										result = Result.Success;
										break;
									}
								}
							}
							finally
							{
								path4.Dispose();
							}
						}
					}
				}
				finally
				{
					path2.Dispose();
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		return result;
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		Result result;
		try
		{
			if (!IsConcatenationFile(ref path))
			{
				result = _baseFileSystem.Get.DeleteFile(ref path);
				result = result.Ret();
			}
			else
			{
				Result internalFileCount = GetInternalFileCount(out var count, ref path);
				if (internalFileCount.IsFailure())
				{
					result = internalFileCount.Miss();
				}
				else
				{
					Path path2 = new Path();
					try
					{
						internalFileCount = path2.Initialize(ref path);
						if (internalFileCount.IsFailure())
						{
							result = internalFileCount.Miss();
						}
						else
						{
							int num = count - 1;
							while (true)
							{
								if (num >= 0)
								{
									internalFileCount = AppendInternalFilePath(ref path2.Ref(), num);
									if (internalFileCount.IsFailure())
									{
										result = internalFileCount.Miss();
										break;
									}
									internalFileCount = _baseFileSystem.Get.DeleteFile(ref path2);
									if (internalFileCount.IsFailure())
									{
										result = internalFileCount.Miss();
										break;
									}
									internalFileCount = path2.RemoveChild();
									if (internalFileCount.IsFailure())
									{
										result = internalFileCount.Miss();
										break;
									}
									num--;
									continue;
								}
								internalFileCount = _baseFileSystem.Get.DeleteDirectoryRecursively(ref path);
								result = ((!internalFileCount.IsFailure()) ? Result.Success : internalFileCount.Miss());
								break;
							}
						}
					}
					finally
					{
						path2.Dispose();
					}
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		return result;
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			Path path2 = new Path();
			try
			{
				Result result = GenerateParentPath(ref path2.Ref(), ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (IsConcatenationFile(ref path2))
				{
					return ResultFs.PathNotFound.Log();
				}
				return _baseFileSystem.Get.CreateDirectory(ref path).Ret();
			}
			finally
			{
				path2.Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			if (IsConcatenationFile(ref path))
			{
				return ResultFs.PathNotFound.Log();
			}
			return _baseFileSystem.Get.DeleteDirectory(ref path).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private Result CleanDirectoryRecursivelyImpl([In][RequiresLocation] ref Path path)
	{
		Utility.FsIterationTaskClosure closure2 = default(Utility.FsIterationTaskClosure);
		closure2.SourceFileSystem = this;
		DirectoryEntry dirEntry = default(DirectoryEntry);
		return Utility.CleanupDirectoryRecursively(this, ref path, ref dirEntry, OnEnterDir, OnExitDir, OnFile, ref closure2).Ret();
		[CompilerGenerated]
		static Result OnEnterDir([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref Utility.FsIterationTaskClosure closure)
		{
			return Result.Success;
		}
		[CompilerGenerated]
		static Result OnExitDir([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref Utility.FsIterationTaskClosure closure)
		{
			return closure.SourceFileSystem.DeleteDirectory(ref path).Ret();
		}
		[CompilerGenerated]
		static Result OnFile([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref Utility.FsIterationTaskClosure closure)
		{
			return closure.SourceFileSystem.DeleteFile(ref path).Ret();
		}
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		bool flag;
		try
		{
			flag = IsConcatenationFile(ref path);
		}
		finally
		{
			scopedLock.Dispose();
		}
		if (flag)
		{
			return ResultFs.PathNotFound.Log();
		}
		Result result = CleanDirectoryRecursivelyImpl(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return _baseFileSystem.Get.DeleteDirectory(ref path).Ret();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		bool flag;
		try
		{
			flag = IsConcatenationFile(ref path);
		}
		finally
		{
			scopedLock.Dispose();
		}
		if (flag)
		{
			return ResultFs.PathNotFound.Log();
		}
		return CleanDirectoryRecursivelyImpl(ref path).Ret();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		Result result;
		try
		{
			if (IsConcatenationFile(ref currentPath))
			{
				result = _baseFileSystem.Get.RenameDirectory(ref currentPath, ref newPath);
				result = result.Ret();
			}
			else
			{
				result = _baseFileSystem.Get.RenameFile(ref currentPath, ref newPath).Ret();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		return result;
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			if (IsConcatenationFile(ref currentPath))
			{
				return ResultFs.PathNotFound.Log();
			}
			return _baseFileSystem.Get.RenameDirectory(ref currentPath, ref newPath).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result GetFileSize(out long size, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			Path path2 = new Path();
			try
			{
				Result result = path2.Initialize(ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				long num = 0L;
				int num2 = 0;
				while (true)
				{
					result = AppendInternalFilePath(ref path2.Ref(), num2);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _baseFileSystem.Get.GetFileSize(out var fileSize, ref path2);
					if (result.IsFailure())
					{
						if (ResultFs.PathNotFound.Includes(result))
						{
							result.Catch();
							size = num;
							result.Handle();
							return Result.Success;
						}
						return result.Miss();
					}
					result = path2.RemoveChild();
					if (result.IsFailure())
					{
						break;
					}
					num += fileSize;
					num2++;
				}
				return result.Miss();
			}
			finally
			{
				path2.Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			if (queryId != 0)
			{
				return ResultFs.UnsupportedQueryEntryForConcatenationFileSystem.Log();
			}
			return _baseFileSystem.Get.SetFileAttributes(ref path, NxFileAttributes.Archive).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoCommit()
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return _baseFileSystem.Get.Commit().Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return _baseFileSystem.Get.CommitProvisionally(counter).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return _baseFileSystem.Get.GetFileSystemAttribute(out outAttribute).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
