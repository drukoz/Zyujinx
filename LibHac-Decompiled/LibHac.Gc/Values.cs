namespace LibHac.Gc;

public static class Values
{
	public const int GcPageSize = 512;

	public const int GcCardKeyAreaPageCount = 8;

	public const int GcCardKeyAreaSize = 4096;

	public const int GcCardHeaderPageAddress = 0;

	public const int GcCardHeaderPageCount = 1;

	public const int GcReservedAreaPageCount = 55;

	public const int GcCertAreaPageAddress = 56;

	public const int GcDeviceCertificatePageCount = 1;

	public const int GcCertAreaPageCount = 64;

	public const int GcPackageIdSize = 8;

	public const int GcPartitionFsHeaderHashSize = 32;

	public const int GcCardDeviceIdSize = 16;

	public const int GcDeviceCertificateSize = 512;

	public const int GcCardImageHashSize = 32;

	public const int GcChallengeCardExistenceResponseSize = 88;

	public const int GcChallengeCardExistenceSeedSize = 15;

	public const int GcChallengeCardExistenceValueSize = 16;

	public const int GcMmcCmd60DataSize = 64;

	public const int GcAsicFirmwareSize = 30720;

	public const int GcAsicSerialNumberLength = 16;

	public const int GcRandomValueSize = 32;

	public const int GcRandomValueForKeyUpdateSocSize = 31;

	public const int GcRsaOaepSeedSize = 32;

	public const int GcAesBlockLength = 16;

	public const int GcRsaKeyLength = 256;

	public const int GcRsaPublicExponentLength = 3;

	public const int GcAesKeyLength = 16;

	public const int GcAesCbcIvLength = 16;

	public const int GcHmacKeyLength = 32;

	public const int GcCvConstLength = 16;

	public const int GcTitleKeyKekIndexMax = 16;

	public const int GcSha256HashLength = 32;

	public const int GcSendCommandMaxCount = 3;

	public const byte GcPaddingU8 = 255;

	public const int GcCertificateSize = 1024;

	public const int GcSocModulusOffset = 304;

	public const int GcCertificateSetSize = 1299;

	public const long UnusedAreaSizeBase = 75497472L;

	public const long MemorySizeBase = 1073741824L;

	public const long AvailableSizeBase = 998244352L;

	public const int Cmd60DefaultTimeOutMilliSeconds = 3500;

	public const int EraseTimeOutMilliSeconds = 10000;
}
