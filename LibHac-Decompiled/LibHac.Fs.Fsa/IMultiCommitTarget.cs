using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs.Fsa;

public interface IMultiCommitTarget
{
	SharedRef<LibHac.FsSrv.Sf.IFileSystem> GetMultiCommitTarget();
}
