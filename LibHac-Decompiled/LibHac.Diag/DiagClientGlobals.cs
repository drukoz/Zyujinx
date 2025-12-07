namespace LibHac.Diag;

internal struct DiagClientGlobals
{
	public HorizonClient Hos;

	public object InitMutex;

	public LogObserverGlobals LogObserver;

	public void Initialize(DiagClient diagClient, HorizonClient horizonClient)
	{
		Hos = horizonClient;
		InitMutex = new object();
	}
}
