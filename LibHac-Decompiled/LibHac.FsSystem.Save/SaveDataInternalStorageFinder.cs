using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem.Save;

public class SaveDataInternalStorageFinder : IInternalStorageFileSystemVisitor, global::System.IDisposable
{
	private U8String _name;

	private bool _isFound;

	public SaveDataInternalStorageFinder(U8Span name)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Visit(U8Span name, IStorage storage)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Visit(U8Span name, global::System.ReadOnlySpan<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsFound()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void VisitImpl(global::System.ReadOnlySpan<byte> name)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
