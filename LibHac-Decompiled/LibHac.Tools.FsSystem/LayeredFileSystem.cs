using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public class LayeredFileSystem : IFileSystem
{
	private class MergedDirectory : IDirectory
	{
		private Path.Stored _path;

		[field: CompilerGenerated]
		private List<IFileSystem> SourceFileSystems
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		private List<IDirectory> SourceDirs
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		private OpenDirectoryMode Mode
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		private HashSet<string> Names
		{
			[CompilerGenerated]
			get;
		} = new HashSet<string>();


		public MergedDirectory(List<IFileSystem> sourceFileSystems, OpenDirectoryMode mode)
		{
			SourceFileSystems = sourceFileSystems;
			SourceDirs = new List<IDirectory>(sourceFileSystems.Count);
			Mode = mode;
		}

		public Result Initialize([In][RequiresLocation] ref Path path)
		{
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			Result result = _path.Initialize(ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
			Enumerator<IFileSystem> enumerator = SourceFileSystems.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					result = enumerator.Current.OpenDirectory(ref uniqueRef.Ref, ref path, Mode);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					SourceDirs.Add(uniqueRef.Release());
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
			return Result.Success;
		}

		protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
		{
			entriesRead = 0L;
			int num = 0;
			for (int i = 0; i < SourceDirs.Count; i++)
			{
				if (num >= entryBuffer.Length)
				{
					break;
				}
				long entriesRead2;
				do
				{
					Result result = SourceDirs[i].Read(out entriesRead2, entryBuffer.Slice(num, 1));
					if (result.IsFailure())
					{
						return result;
					}
					if (entriesRead2 == 1 && Names.Add(StringUtils.Utf8ZToString(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in entryBuffer[num].Name, 769))))
					{
						num++;
					}
				}
				while (entriesRead2 != 0L && num < entryBuffer.Length);
			}
			entriesRead = num;
			return Result.Success;
		}

		protected override Result DoGetEntryCount(out long entryCount)
		{
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			entryCount = 0L;
			long num = 0L;
			DirectoryEntry reference = default(DirectoryEntry);
			HashSet<string> val = new HashSet<string>();
			Path path = _path.DangerousGetPath();
			try
			{
				using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
				Enumerator<IFileSystem> enumerator = SourceFileSystems.GetEnumerator();
				try
				{
					while (enumerator.MoveNext())
					{
						Result result = enumerator.Current.OpenDirectory(ref uniqueRef.Ref, ref path, Mode);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						long entriesRead;
						do
						{
							result = uniqueRef.Get.Read(out entriesRead, SpanHelpers.AsSpan(ref reference));
							if (result.IsFailure())
							{
								return result.Miss();
							}
							if (entriesRead == 1 && val.Add(StringUtils.Utf8ZToString(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in reference.Name, 769))))
							{
								num++;
							}
						}
						while (entriesRead != 0L);
					}
				}
				finally
				{
					((global::System.IDisposable)enumerator).Dispose();
				}
				entryCount = num;
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
	}

	/// <summary>
	/// List of source <see cref="T:LibHac.Fs.Fsa.IFileSystem" />s.
	/// Filesystems at the beginning of the list will take precedence over those later in the list.
	/// </summary>
	[field: CompilerGenerated]
	private List<IFileSystem> Sources
	{
		[CompilerGenerated]
		get;
	} = new List<IFileSystem>();


	/// <summary>
	/// Creates a new <see cref="T:LibHac.Tools.FsSystem.LayeredFileSystem" /> from the input <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> objects.
	/// </summary>
	/// <param name="lowerFileSystem">The base <see cref="T:LibHac.Fs.Fsa.IFileSystem" />.</param>
	/// <param name="upperFileSystem">The <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> to be layered on top of the <paramref name="lowerFileSystem" />.</param>
	public LayeredFileSystem(IFileSystem lowerFileSystem, IFileSystem upperFileSystem)
	{
		Sources.Add(upperFileSystem);
		Sources.Add(lowerFileSystem);
	}

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Tools.FsSystem.LayeredFileSystem" /> from the input <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> objects.
	/// </summary>
	/// <param name="sourceFileSystems">An <see cref="T:System.Collections.Generic.IList`1" /> containing the <see cref="T:LibHac.Fs.Fsa.IFileSystem" />s
	/// used to create the <see cref="T:LibHac.Tools.FsSystem.LayeredFileSystem" />. Filesystems at the beginning of the list will take
	/// precedence over those later in the list.</param>
	public LayeredFileSystem(global::System.Collections.Generic.IList<IFileSystem> sourceFileSystems)
	{
		Sources.AddRange((global::System.Collections.Generic.IEnumerable<IFileSystem>)sourceFileSystems);
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		List<IFileSystem> val = null;
		IFileSystem fileSystem = null;
		Enumerator<IFileSystem> enumerator = Sources.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				IFileSystem current = enumerator.Current;
				DirectoryEntryType entryType;
				Result entryType2 = current.GetEntryType(out entryType, ref path);
				if (entryType2.IsSuccess())
				{
					if (entryType == DirectoryEntryType.File && fileSystem == null)
					{
						return ResultFs.PathNotFound.Log();
					}
					if (entryType == DirectoryEntryType.Directory)
					{
						if (fileSystem == null)
						{
							fileSystem = current;
						}
						else if (val == null)
						{
							List<IFileSystem> obj = new List<IFileSystem>();
							obj.Add(fileSystem);
							obj.Add(current);
							val = obj;
						}
						else
						{
							val.Add(current);
						}
					}
				}
				else if (!ResultFs.PathNotFound.Includes(entryType2))
				{
					return entryType2;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		if (val != null)
		{
			using (UniqueRef<MergedDirectory> uniqueRef = new UniqueRef<MergedDirectory>(new MergedDirectory(val, mode)))
			{
				Result result = uniqueRef.Get.Initialize(ref path);
				if (result.IsSuccess())
				{
					outDirectory.Set(ref uniqueRef.Ref);
				}
				return result;
			}
		}
		if (fileSystem != null)
		{
			using (UniqueRef<IDirectory> uniqueRef2 = default(UniqueRef<IDirectory>))
			{
				Result result2 = fileSystem.OpenDirectory(ref uniqueRef2.Ref, ref path, mode);
				if (result2.IsSuccess())
				{
					outDirectory.Set(ref uniqueRef2.Ref);
				}
				return result2;
			}
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<IFileSystem> enumerator = Sources.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				IFileSystem current = enumerator.Current;
				DirectoryEntryType entryType;
				Result entryType2 = current.GetEntryType(out entryType, ref path);
				if (entryType2.IsSuccess())
				{
					switch (entryType)
					{
					case DirectoryEntryType.File:
						return current.OpenFile(ref outFile, ref path, mode);
					case DirectoryEntryType.Directory:
						return ResultFs.PathNotFound.Log();
					}
				}
				else if (!ResultFs.PathNotFound.Includes(entryType2))
				{
					return entryType2;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		UnsafeHelpers.SkipParamInit<DirectoryEntryType>(out entryType);
		Enumerator<IFileSystem> enumerator = Sources.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				if (enumerator.Current.GetEntryType(out var entryType2, ref path).IsSuccess())
				{
					entryType = entryType2;
					return Result.Success;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		UnsafeHelpers.SkipParamInit<FileTimeStampRaw>(out timeStamp);
		Enumerator<IFileSystem> enumerator = Sources.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				IFileSystem current = enumerator.Current;
				if (current.GetEntryType(out var _, ref path).IsSuccess())
				{
					return current.GetFileTimeStampRaw(out timeStamp, ref path);
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<IFileSystem> enumerator = Sources.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				IFileSystem current = enumerator.Current;
				if (current.GetEntryType(out var _, ref path).IsSuccess())
				{
					return current.QueryEntry(outBuffer, inBuffer, queryId, ref path);
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoCommit()
	{
		return Result.Success;
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return ResultFs.UnsupportedOperation.Log();
	}
}
