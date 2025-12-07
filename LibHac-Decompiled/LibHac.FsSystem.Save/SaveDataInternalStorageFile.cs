using System;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem.Save;

public class SaveDataInternalStorageFile : IFile
{
	private IInternalStorageFileSystem _fileSystem;

	private OpenMode _openMode;

	private Array64<byte> _name;

	private IHash256GeneratorFactorySelector _hashGeneratorFactorySelector;

	private HashSalt _hashSalt;

	public SaveDataInternalStorageFile(IInternalStorageFileSystem fileSystem, U8Span name, OpenMode openMode, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, HashSalt hashSalt)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoFlush()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoSetSize(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetSize(out long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
