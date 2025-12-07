using System;
using LibHac.Fs.Dbm.Impl;

namespace LibHac.Fs.Dbm;

public class DirectoryObjectTemplate<TDirName, TFileName> where TDirName : unmanaged where TFileName : unmanaged
{
	private FileSystemObjectTemplate<TDirName, TFileName> _fileSystem;

	private DirectoryInfo _directoryInfo;

	private HierarchicalFileTableTemplate<TDirName, TFileName, DirectoryInfo, FileInfo>.DirectoryKey _directoryKey;

	private HierarchicalFileTableTemplate<TDirName, TFileName, DirectoryInfo, FileInfo>.FindIndex _findIndex;

	public DirectoryObjectTemplate()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CountFile(out uint outCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CountDirectory(out uint outCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FindNextDirectory(out TDirName outDirectoryName, out bool outIsFinished)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FindNextFile(out long outFileSize, out TFileName outFileName, out bool outIsFinished)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FindOpen()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal ref DirectoryInfo GetDirectoryInfo()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Notify(out bool outIsFinished, long id, bool isFile)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal void Initialize(FileSystemObjectTemplate<TDirName, TFileName> fileSystem, in HierarchicalFileTableTemplate<TDirName, TFileName, DirectoryInfo, FileInfo>.DirectoryKey directoryKey)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
