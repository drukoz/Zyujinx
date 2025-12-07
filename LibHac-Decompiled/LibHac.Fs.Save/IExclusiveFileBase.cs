using LibHac.Fs.Fsa;

namespace LibHac.Fs.Save;

public abstract class IExclusiveFileBase : IFile
{
	public abstract OpenMode GetMode();
}
