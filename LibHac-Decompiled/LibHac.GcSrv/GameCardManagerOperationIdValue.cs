namespace LibHac.GcSrv;

/// <summary>
/// The operations that <see cref="T:LibHac.GcSrv.GameCardManager" /> can perform on the game card ASIC and writable game cards.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public enum GameCardManagerOperationIdValue
{
	Finalize = 1,
	GetHandle,
	IsGameCardActivationValid,
	GetInitializationResult,
	GetGameCardErrorInfo,
	GetGameCardErrorReportInfo,
	SetVerifyEnableFlag,
	GetGameCardAsicInfo,
	GetGameCardDeviceIdForProdCard,
	EraseAndWriteParamDirectly,
	ReadParamDirectly,
	WriteToGameCardDirectly,
	ForceErase,
	SimulateDetectionEventSignaled,
	GetGameCardAsicCertificate
}
