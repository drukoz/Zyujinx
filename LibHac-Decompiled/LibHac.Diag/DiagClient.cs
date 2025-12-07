namespace LibHac.Diag;

public class DiagClient
{
	internal DiagClientGlobals Globals;

	public DiagClientImpl Impl => new DiagClientImpl(this);

	internal HorizonClient Hos => Globals.Hos;

	public DiagClient(HorizonClient horizonClient)
	{
		Globals.Initialize(this, horizonClient);
	}
}
