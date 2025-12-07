using System;
using LibHac.Fs.Dbm;
using LibHac.Fs.Fsa;

namespace LibHac.Fs.Save;

public class SaveDataDirectoryImpl : IExclusiveDirectoryBase
{
	private DirectoryObjectTemplate<DirectoryName, FileName> _directoryObject;

	private OpenDirectoryMode _mode;

	internal SaveDataDirectoryImpl(OpenDirectoryMode mode)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private DirectoryObjectTemplate<DirectoryName, FileName> GetDirectoryObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result Initialize()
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

	public override Result NotifyDelete(long id, bool isFile)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
