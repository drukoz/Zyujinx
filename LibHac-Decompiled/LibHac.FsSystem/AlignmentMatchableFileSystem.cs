using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

public class AlignmentMatchableFileSystem : ForwardingFileSystem
{
	public AlignmentMatchableFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem)
		: base(ref baseFileSystem)
	{
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		Result result = BaseFileSystem.Get.OpenFile(ref uniqueRef.Ref, ref path, mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!((global::System.Enum)mode).HasFlag((global::System.Enum)OpenMode.Read))
		{
			using UniqueRef<IFile> uniqueRef2 = new UniqueRef<IFile>(new AlignmentMatchingFile(ref uniqueRef.Ref, mode));
			outFile.Set(ref uniqueRef2.Ref);
		}
		else
		{
			outFile.Set(ref uniqueRef.Ref);
		}
		return Result.Success;
	}
}
