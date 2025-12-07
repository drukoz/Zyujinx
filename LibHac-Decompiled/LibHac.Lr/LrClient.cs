using System;

namespace LibHac.Lr;

public class LrClient : global::System.IDisposable
{
	internal LrClientGlobals Globals;

	internal HorizonClient Hos => Globals.Hos;

	public LrClient(HorizonClient horizonClient)
	{
		Globals.Initialize(this, horizonClient);
	}

	public void Dispose()
	{
		Globals.Dispose();
	}
}
