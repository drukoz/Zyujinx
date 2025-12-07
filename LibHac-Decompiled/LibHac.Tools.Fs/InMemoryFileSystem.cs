using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.FsSystem;
using LibHac.Util;

namespace LibHac.Tools.Fs;

/// <summary>
/// A filesystem stored in-memory. Mainly used for testing.
/// </summary>
public class InMemoryFileSystem : IAttributeFileSystem
{
	private class MemoryFile : IFile
	{
		[field: CompilerGenerated]
		private OpenMode Mode
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		private MemoryStreamAccessor BaseStream
		{
			[CompilerGenerated]
			get;
		}

		public MemoryFile(OpenMode mode, MemoryStreamAccessor buffer)
		{
			BaseStream = buffer;
			Mode = mode;
		}

		protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
		{
			if (!((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenMode.Read))
			{
				bytesRead = 0L;
				return ResultFs.ReadUnpermitted.Log();
			}
			return BaseStream.Read(out bytesRead, offset, destination);
		}

		protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
		{
			if (!((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenMode.Write))
			{
				return ResultFs.WriteUnpermitted.Log();
			}
			return BaseStream.Write(offset, source, ((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenMode.AllowAppend));
		}

		protected override Result DoFlush()
		{
			return BaseStream.Flush();
		}

		protected override Result DoSetSize(long size)
		{
			return BaseStream.SetSize(size);
		}

		protected override Result DoGetSize(out long size)
		{
			return BaseStream.GetSize(out size);
		}

		protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	private class MemoryDirectory : IDirectory
	{
		[field: CompilerGenerated]
		private OpenDirectoryMode Mode
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		private DirectoryNode Directory
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		private DirectoryNode CurrentDir
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		private FileNode CurrentFile
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		public MemoryDirectory(DirectoryNode directory, OpenDirectoryMode mode)
		{
			Mode = mode;
			Directory = directory;
			CurrentDir = directory.ChildDirectory;
			CurrentFile = directory.ChildFile;
		}

		protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
		{
			int num = 0;
			if (((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenDirectoryMode.Directory))
			{
				while (CurrentDir != null && num < entryBuffer.Length)
				{
					ref DirectoryEntry reference = ref entryBuffer[num];
					StringUtils.Copy(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array769<byte>, byte>(ref reference.Name, 769), CurrentDir.Name);
					_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array769<byte>, byte>(ref reference.Name, 768) = 0;
					reference.Type = DirectoryEntryType.Directory;
					reference.Attributes = CurrentDir.Attributes;
					reference.Size = 0L;
					num++;
					CurrentDir = CurrentDir.Next;
				}
			}
			if (((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenDirectoryMode.File))
			{
				while (CurrentFile != null && num < entryBuffer.Length)
				{
					ref DirectoryEntry reference2 = ref entryBuffer[num];
					StringUtils.Copy(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array769<byte>, byte>(ref reference2.Name, 769), CurrentFile.Name);
					_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array769<byte>, byte>(ref reference2.Name, 768) = 0;
					reference2.Type = DirectoryEntryType.File;
					reference2.Attributes = CurrentFile.Attributes;
					Result size = CurrentFile.File.GetSize(out reference2.Size);
					if (size.IsFailure())
					{
						entriesRead = 0L;
						return size;
					}
					num++;
					CurrentFile = CurrentFile.Next;
				}
			}
			entriesRead = num;
			return Result.Success;
		}

		protected override Result DoGetEntryCount(out long entryCount)
		{
			long num = 0L;
			if (((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenDirectoryMode.Directory))
			{
				for (DirectoryNode directoryNode = Directory.ChildDirectory; directoryNode != null; directoryNode = directoryNode.Next)
				{
					num++;
				}
			}
			if (((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenDirectoryMode.File))
			{
				for (FileNode fileNode = Directory.ChildFile; fileNode != null; fileNode = fileNode.Next)
				{
					num++;
				}
			}
			entryCount = num;
			return Result.Success;
		}
	}

	/// <summary>
	/// Provides exclusive access to a <see cref="T:System.IO.MemoryStream" /> object.
	/// Used by <see cref="T:LibHac.Tools.Fs.InMemoryFileSystem.MemoryFile" /> to enable opening a file multiple times with differing permissions.
	/// </summary>
	private class MemoryStreamAccessor
	{
		private const int MemStreamMaxLength = 2147483647;

		[field: CompilerGenerated]
		private MemoryStream BaseStream
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		private object Locker
		{
			[CompilerGenerated]
			get;
		} = new object();


		public MemoryStreamAccessor(MemoryStream stream)
		{
			BaseStream = stream;
		}

		public Result Read(out long bytesRead, long offset, global::System.Span<byte> destination)
		{
			lock (Locker)
			{
				if (offset > ((Stream)BaseStream).Length)
				{
					bytesRead = 0L;
					return ResultFs.OutOfRange.Log();
				}
				((Stream)BaseStream).Position = offset;
				bytesRead = ((Stream)BaseStream).Read(destination);
				return Result.Success;
			}
		}

		public Result Write(long offset, global::System.ReadOnlySpan<byte> source, bool allowAppend)
		{
			lock (Locker)
			{
				if (offset + source.Length > ((Stream)BaseStream).Length)
				{
					if (!allowAppend)
					{
						return ResultFs.FileExtensionWithoutOpenModeAllowAppend.Log();
					}
					if (offset + source.Length > 2147483647)
					{
						return ResultFs.OutOfRange.Log();
					}
				}
				((Stream)BaseStream).Position = offset;
				((Stream)BaseStream).Write(source);
				return Result.Success;
			}
		}

		public Result Flush()
		{
			return Result.Success;
		}

		public Result SetSize(long size)
		{
			lock (Locker)
			{
				if (size > 2147483647)
				{
					return ResultFs.OutOfRange.Log();
				}
				((Stream)BaseStream).SetLength(size);
				return Result.Success;
			}
		}

		public Result GetSize(out long size)
		{
			size = ((Stream)BaseStream).Length;
			return Result.Success;
		}
	}

	private class FileNode
	{
		[field: CompilerGenerated]
		public MemoryStreamAccessor File
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public DirectoryNode Parent
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public U8String Name
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public NxFileAttributes Attributes
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public FileNode Next
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}
	}

	private class DirectoryNode
	{
		private NxFileAttributes _attributes = NxFileAttributes.Directory;

		public NxFileAttributes Attributes
		{
			get
			{
				return _attributes;
			}
			set
			{
				_attributes = value | NxFileAttributes.Directory;
			}
		}

		[field: CompilerGenerated]
		public DirectoryNode Parent
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public U8String Name
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public DirectoryNode Next
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public DirectoryNode ChildDirectory
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public FileNode ChildFile
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}
	}

	private class FileTable
	{
		private DirectoryNode _root;

		public FileTable()
		{
			_root = new DirectoryNode();
			_root.Name = new U8String("");
		}

		public Result AddFile(U8Span path)
		{
			U8Span path2 = new U8Span(PathTools.GetParentDirectory(path));
			DirectoryNode directory;
			Result result = FindDirectory(path2, out directory);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			U8Span name = new U8Span(PathTools.GetLastSegment(path));
			return AddFile(name, directory);
		}

		public Result AddDirectory(U8Span path)
		{
			U8Span path2 = new U8Span(PathTools.GetParentDirectory(path));
			DirectoryNode directory;
			Result result = FindDirectory(path2, out directory);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			U8Span name = new U8Span(PathTools.GetLastSegment(path));
			return AddDirectory(name, directory);
		}

		public Result GetFile(U8Span path, out FileNode file)
		{
			return FindFile(path, out file);
		}

		public Result GetDirectory(U8Span path, out DirectoryNode dir)
		{
			return FindDirectory(path, out dir);
		}

		public Result RenameDirectory(U8Span oldPath, U8Span newPath)
		{
			Result result = FindDirectory(oldPath, out var directory);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			U8Span path = new U8Span(PathTools.GetParentDirectory(newPath));
			result = FindDirectory(path, out var directory2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			U8Span value = new U8Span(PathTools.GetLastSegment(newPath));
			if (TryFindChildDirectory(value, directory2, out var _) || TryFindChildFile(value, directory2, out var _))
			{
				return ResultFs.PathAlreadyExists.Log();
			}
			if (directory.Parent != directory2)
			{
				if (!UnlinkDirectory(directory))
				{
					return ResultFs.PreconditionViolation.Log();
				}
				LinkDirectory(directory, directory2);
			}
			if (StringUtils.Compare(directory.Name, value) != 0)
			{
				directory.Name = value.ToU8String();
			}
			return Result.Success;
		}

		public Result RenameFile(U8Span oldPath, U8Span newPath)
		{
			Result result = FindFile(oldPath, out var file);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			U8Span path = new U8Span(PathTools.GetParentDirectory(newPath));
			result = FindDirectory(path, out var directory);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			U8Span value = new U8Span(PathTools.GetLastSegment(newPath));
			if (TryFindChildDirectory(value, directory, out var _) || TryFindChildFile(value, directory, out var _))
			{
				return ResultFs.PathAlreadyExists.Log();
			}
			if (file.Parent != directory)
			{
				if (!UnlinkFile(file))
				{
					return ResultFs.PreconditionViolation.Log();
				}
				LinkFile(file, directory);
			}
			if (StringUtils.Compare(file.Name, value) != 0)
			{
				file.Name = value.ToU8String();
			}
			return Result.Success;
		}

		public Result DeleteDirectory(U8Span path, bool recursive)
		{
			DirectoryNode directory;
			Result result = FindDirectory(path, out directory);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (!recursive && (directory.ChildDirectory != null || directory.ChildFile != null))
			{
				return ResultFs.DirectoryNotEmpty.Log();
			}
			UnlinkDirectory(directory);
			return Result.Success;
		}

		public Result DeleteFile(U8Span path)
		{
			FileNode file;
			Result result = FindFile(path, out file);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			UnlinkFile(file);
			return Result.Success;
		}

		public Result CleanDirectory(U8Span path)
		{
			DirectoryNode directory;
			Result result = FindDirectory(path, out directory);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			directory.ChildDirectory = null;
			directory.ChildFile = null;
			return Result.Success;
		}

		private Result AddFile(U8Span name, DirectoryNode parent)
		{
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Expected O, but got Unknown
			if (TryFindChildDirectory(name, parent, out var _))
			{
				return ResultFs.PathAlreadyExists.Log();
			}
			if (TryFindChildFile(name, parent, out var _))
			{
				return ResultFs.PathAlreadyExists.Log();
			}
			FileNode file = new FileNode
			{
				Name = name.ToU8String(),
				File = new MemoryStreamAccessor(new MemoryStream())
			};
			LinkFile(file, parent);
			return Result.Success;
		}

		private Result AddDirectory(U8Span name, DirectoryNode parent)
		{
			if (TryFindChildDirectory(name, parent, out var _))
			{
				return ResultFs.PathAlreadyExists.Log();
			}
			if (TryFindChildFile(name, parent, out var _))
			{
				return ResultFs.PathAlreadyExists.Log();
			}
			DirectoryNode dir = new DirectoryNode
			{
				Name = name.ToU8String()
			};
			LinkDirectory(dir, parent);
			return Result.Success;
		}

		private Result FindFile(U8Span path, out FileNode file)
		{
			U8Span path2 = new U8Span(PathTools.GetParentDirectory(path));
			DirectoryNode directory;
			Result result = FindDirectory(path2, out directory);
			if (result.IsFailure())
			{
				UnsafeHelpers.SkipParamInit<FileNode>(out file);
				return result;
			}
			U8Span name = new U8Span(PathTools.GetLastSegment(path));
			if (TryFindChildFile(name, directory, out file))
			{
				return Result.Success;
			}
			return ResultFs.PathNotFound.Log();
		}

		private Result FindDirectory(U8Span path, out DirectoryNode directory)
		{
			PathParser pathParser = new PathParser(path);
			DirectoryNode directoryNode = _root;
			while (pathParser.MoveNext())
			{
				U8Span name = new U8Span(pathParser.GetCurrent());
				if (name.IsEmpty() && pathParser.IsFinished())
				{
					break;
				}
				if (!TryFindChildDirectory(name, directoryNode, out var child))
				{
					UnsafeHelpers.SkipParamInit<DirectoryNode>(out directory);
					return ResultFs.PathNotFound.Log();
				}
				directoryNode = child;
			}
			directory = directoryNode;
			return Result.Success;
		}

		private bool TryFindChildDirectory(U8Span name, DirectoryNode parent, out DirectoryNode child)
		{
			for (DirectoryNode directoryNode = parent.ChildDirectory; directoryNode != null; directoryNode = directoryNode.Next)
			{
				if (StringUtils.Compare(name, directoryNode.Name) == 0)
				{
					child = directoryNode;
					return true;
				}
			}
			UnsafeHelpers.SkipParamInit<DirectoryNode>(out child);
			return false;
		}

		private bool TryFindChildFile(U8Span name, DirectoryNode parent, out FileNode child)
		{
			for (FileNode fileNode = parent.ChildFile; fileNode != null; fileNode = fileNode.Next)
			{
				if (StringUtils.Compare(name, fileNode.Name) == 0)
				{
					child = fileNode;
					return true;
				}
			}
			UnsafeHelpers.SkipParamInit<FileNode>(out child);
			return false;
		}

		private void LinkDirectory(DirectoryNode dir, DirectoryNode parentDir)
		{
			dir.Next = parentDir.ChildDirectory;
			dir.Parent = parentDir;
			parentDir.ChildDirectory = dir;
		}

		private bool UnlinkDirectory(DirectoryNode dir)
		{
			DirectoryNode parent = dir.Parent;
			if (parent.ChildDirectory == null)
			{
				return false;
			}
			if (parent.ChildDirectory == dir)
			{
				parent.ChildDirectory = dir.Next;
				dir.Parent = null;
				return true;
			}
			for (DirectoryNode directoryNode = parent.ChildDirectory; directoryNode != null; directoryNode = directoryNode.Next)
			{
				if (directoryNode.Next == dir)
				{
					directoryNode.Next = dir.Next;
					dir.Parent = null;
					return true;
				}
			}
			return false;
		}

		private void LinkFile(FileNode file, DirectoryNode parentDir)
		{
			file.Next = parentDir.ChildFile;
			file.Parent = parentDir;
			parentDir.ChildFile = file;
		}

		private bool UnlinkFile(FileNode file)
		{
			DirectoryNode parent = file.Parent;
			if (parent.ChildFile == null)
			{
				return false;
			}
			if (parent.ChildFile == file)
			{
				parent.ChildFile = file.Next;
				file.Parent = null;
				return true;
			}
			for (FileNode fileNode = parent.ChildFile; fileNode != null; fileNode = fileNode.Next)
			{
				if (fileNode.Next == file)
				{
					fileNode.Next = file.Next;
					file.Parent = null;
					return true;
				}
			}
			return false;
		}
	}

	[field: CompilerGenerated]
	private FileTable FsTable
	{
		[CompilerGenerated]
		get;
	}

	public InMemoryFileSystem()
	{
		FsTable = new FileTable();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return FsTable.AddDirectory(new U8Span(path.GetString()));
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path, NxFileAttributes archiveAttribute)
	{
		Result result = FsTable.AddDirectory(new U8Span(path.GetString()));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = FsTable.GetDirectory(new U8Span(path.GetString()), out var dir);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		dir.Attributes = archiveAttribute;
		return Result.Success;
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		Result result = FsTable.AddFile(new U8Span(path.GetString()));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = FsTable.GetFile(new U8Span(path.GetString()), out var file);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return file.File.SetSize(size);
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return FsTable.DeleteDirectory(new U8Span(path.GetString()), recursive: false);
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return FsTable.DeleteDirectory(new U8Span(path.GetString()), recursive: true);
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return FsTable.CleanDirectory(new U8Span(path.GetString()));
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return FsTable.DeleteFile(new U8Span(path.GetString()));
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		DirectoryNode dir;
		Result directory = FsTable.GetDirectory(new U8Span(path.GetString()), out dir);
		if (directory.IsFailure())
		{
			return directory.Miss();
		}
		outDirectory.Reset(new MemoryDirectory(dir, mode));
		return Result.Success;
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		FileNode file;
		Result file2 = FsTable.GetFile(new U8Span(path.GetString()), out file);
		if (file2.IsFailure())
		{
			return file2.Miss();
		}
		outFile.Reset(new MemoryFile(mode, file.File));
		return Result.Success;
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return FsTable.RenameDirectory(new U8Span(currentPath.GetString()), new U8Span(newPath.GetString()));
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return FsTable.RenameFile(new U8Span(currentPath.GetString()), new U8Span(newPath.GetString()));
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<DirectoryEntryType>(out entryType);
		if (FsTable.GetFile(new U8Span(path.GetString()), out var _).IsSuccess())
		{
			entryType = DirectoryEntryType.File;
			return Result.Success;
		}
		if (FsTable.GetDirectory(new U8Span(path.GetString()), out var _).IsSuccess())
		{
			entryType = DirectoryEntryType.Directory;
			return Result.Success;
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoCommit()
	{
		return Result.Success;
	}

	protected override Result DoGetFileAttributes(out NxFileAttributes attributes, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<NxFileAttributes>(out attributes);
		if (FsTable.GetFile(new U8Span(path.GetString()), out var file).IsSuccess())
		{
			attributes = file.Attributes;
			return Result.Success;
		}
		if (FsTable.GetDirectory(new U8Span(path.GetString()), out var dir).IsSuccess())
		{
			attributes = dir.Attributes;
			return Result.Success;
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoSetFileAttributes([In][RequiresLocation] ref Path path, NxFileAttributes attributes)
	{
		if (FsTable.GetFile(new U8Span(path.GetString()), out var file).IsSuccess())
		{
			file.Attributes = attributes;
			return Result.Success;
		}
		if (FsTable.GetDirectory(new U8Span(path.GetString()), out var dir).IsSuccess())
		{
			dir.Attributes = attributes;
			return Result.Success;
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoGetFileSize(out long fileSize, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out fileSize);
		if (FsTable.GetFile(new U8Span(path.GetString()), out var file).IsSuccess())
		{
			return file.File.GetSize(out fileSize);
		}
		return ResultFs.PathNotFound.Log();
	}
}
