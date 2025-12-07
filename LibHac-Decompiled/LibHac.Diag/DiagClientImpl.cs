namespace LibHac.Diag;

public readonly struct DiagClientImpl
{
	internal readonly DiagClient Diag;

	internal HorizonClient Hos => Diag.Hos;

	internal ref DiagClientGlobals Globals => ref Diag.Globals;

	internal DiagClientImpl(DiagClient parentClient)
	{
		Diag = parentClient;
	}
}
