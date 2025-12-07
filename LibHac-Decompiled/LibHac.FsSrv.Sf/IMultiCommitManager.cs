using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.FsSrv.Sf;

public interface IMultiCommitManager : global::System.IDisposable
{
	Result Add([In][RequiresLocation] ref SharedRef<IFileSystem> fileSystem);

	Result Commit();
}
