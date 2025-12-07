using System;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Os;

namespace LibHac.Fs.Save;

public class ExclusiveDirectory : IDirectory, IExclusiveObject
{
	private IExclusiveObject _next;

	private long _id;

	private ExclusiveFileSystem _fileSystem;

	private UniqueRef<IExclusiveDirectoryBase> _baseDirectory;

	private SdkMutex _fileOperationLock;

	public long GetId()
	{
		return _id;
	}

	public IExclusiveObject GetNext()
	{
		return _next;
	}

	public void SetId(long id)
	{
		_id = id;
	}

	public void SetNext(IExclusiveObject nextObject)
	{
		_next = nextObject;
	}

	public ExclusiveDirectory(ref UniqueRef<IExclusiveDirectoryBase> baseDirectory, long id, ExclusiveFileSystem fileSystem, SdkMutex fileOperationLock)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public OpenMode GetMode()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsFile()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetEntryCount(out long entryCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result NotifyDelete(long id, bool isFile)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void NotifyFileSystemDestructed()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
