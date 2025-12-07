using System;

namespace LibHac.FsSrv.Sf;

public interface IWiper : global::System.IDisposable
{
	Result Startup(out long spaceToWipe);

	Result Process(out long remainingSpaceToWipe);
}
