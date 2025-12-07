using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;

namespace LibHac.FsSrv.Impl;

public class AsynchronousAccessFileSystem : ForwardingFileSystem
{
	public AsynchronousAccessFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem)
		: base(ref baseFileSystem)
	{
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		return base.DoOpenFile(ref outFile, ref path, mode);
	}
}
