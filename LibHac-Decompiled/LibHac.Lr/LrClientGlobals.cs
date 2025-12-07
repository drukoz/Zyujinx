using System;
using LibHac.Common;

namespace LibHac.Lr;

[NonCopyable]
internal struct LrClientGlobals : global::System.IDisposable
{
	public HorizonClient Hos;

	public LrServiceGlobals LrService;

	public void Initialize(LrClient lrClient, HorizonClient horizonClient)
	{
		Hos = horizonClient;
		LrService.Initialize();
	}

	public void Dispose()
	{
		LrService.Dispose();
	}
}
