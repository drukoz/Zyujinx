using LibHac.Fs.Fsa;

namespace LibHac.Fs.Save;

public abstract class IExclusiveDirectoryBase : IDirectory
{
	public abstract Result NotifyDelete(long id, bool isFile);
}
