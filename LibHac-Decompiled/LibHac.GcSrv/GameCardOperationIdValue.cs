namespace LibHac.GcSrv;

/// <summary>
/// The operations that <see cref="T:LibHac.GcSrv.GameCardDeviceOperator" /> can perform on the inserted game card.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public enum GameCardOperationIdValue
{
	EraseGameCard = 1,
	GetGameCardIdSet,
	GetGameCardDeviceId,
	GetGameCardImageHash,
	GetGameCardDeviceCertificate,
	ChallengeCardExistence,
	GetGameCardStatus
}
