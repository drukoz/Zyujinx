using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem.Save;

internal class _003CSaveDataInternalStorageFile_003EF04854349B5EF3CF52E9FE86FBC5B24E2948AC50DB7668EED4C1D3D7C4B25AAA4__SaveDataInternalStorageFileAccessor : IInternalStorageFileSystemVisitor, global::System.IDisposable
{
	public delegate Result MemoryFunction(global::System.ReadOnlySpan<byte> buffer);

	public delegate Result FileFunction(IFile file);

	public _003CSaveDataInternalStorageFile_003EF04854349B5EF3CF52E9FE86FBC5B24E2948AC50DB7668EED4C1D3D7C4B25AAA4__SaveDataInternalStorageFileAccessor(U8Span name, OpenMode mode, FileFunction fileFunction, MemoryFunction memoryFunction, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, in HashSalt hashSalt)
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
}
