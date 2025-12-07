namespace LibHac.Ncm;

public readonly struct SystemDataId
{
	public readonly ulong Value;

	public static SystemDataId Start => new SystemDataId(72057594037929984uL);

	public static SystemDataId CertStore => new SystemDataId(72057594037929984uL);

	public static SystemDataId ErrorMessage => new SystemDataId(72057594037929985uL);

	public static SystemDataId MiiModel => new SystemDataId(72057594037929986uL);

	public static SystemDataId BrowserDll => new SystemDataId(72057594037929987uL);

	public static SystemDataId Help => new SystemDataId(72057594037929988uL);

	public static SystemDataId SharedFont => new SystemDataId(72057594037929989uL);

	public static SystemDataId NgWord => new SystemDataId(72057594037929990uL);

	public static SystemDataId SsidList => new SystemDataId(72057594037929991uL);

	public static SystemDataId Dictionary => new SystemDataId(72057594037929992uL);

	public static SystemDataId SystemVersion => new SystemDataId(72057594037929993uL);

	public static SystemDataId AvatarImage => new SystemDataId(72057594037929994uL);

	public static SystemDataId LocalNews => new SystemDataId(72057594037929995uL);

	public static SystemDataId Eula => new SystemDataId(72057594037929996uL);

	public static SystemDataId UrlBlackList => new SystemDataId(72057594037929997uL);

	public static SystemDataId TimeZoneBinar => new SystemDataId(72057594037929998uL);

	public static SystemDataId CertStoreCruiser => new SystemDataId(72057594037929999uL);

	public static SystemDataId FontNintendoExtension => new SystemDataId(72057594037930000uL);

	public static SystemDataId FontStandard => new SystemDataId(72057594037930001uL);

	public static SystemDataId FontKorean => new SystemDataId(72057594037930002uL);

	public static SystemDataId FontChineseTraditional => new SystemDataId(72057594037930003uL);

	public static SystemDataId FontChineseSimple => new SystemDataId(72057594037930004uL);

	public static SystemDataId FontBfcpx => new SystemDataId(72057594037930005uL);

	public static SystemDataId SystemUpdate => new SystemDataId(72057594037930006uL);

	public static SystemDataId FirmwareDebugSettings => new SystemDataId(72057594037930008uL);

	public static SystemDataId BootImagePackage => new SystemDataId(72057594037930009uL);

	public static SystemDataId BootImagePackageSafe => new SystemDataId(72057594037930010uL);

	public static SystemDataId BootImagePackageExFat => new SystemDataId(72057594037930011uL);

	public static SystemDataId BootImagePackageExFatSafe => new SystemDataId(72057594037930012uL);

	public static SystemDataId FatalMessage => new SystemDataId(72057594037930013uL);

	public static SystemDataId ControllerIcon => new SystemDataId(72057594037930014uL);

	public static SystemDataId PlatformConfigIcosa => new SystemDataId(72057594037930015uL);

	public static SystemDataId PlatformConfigCopper => new SystemDataId(72057594037930016uL);

	public static SystemDataId PlatformConfigHoag => new SystemDataId(72057594037930017uL);

	public static SystemDataId ControllerFirmware => new SystemDataId(72057594037930018uL);

	public static SystemDataId NgWord2 => new SystemDataId(72057594037930019uL);

	public static SystemDataId PlatformConfigIcosaMariko => new SystemDataId(72057594037930020uL);

	public static SystemDataId ApplicationBlackList => new SystemDataId(72057594037930021uL);

	public static SystemDataId RebootlessSystemUpdateVersion => new SystemDataId(72057594037930022uL);

	public static SystemDataId ContentActionTable => new SystemDataId(72057594037930023uL);

	public static SystemDataId End => new SystemDataId(72057594037932031uL);

	public SystemDataId(ulong value)
	{
		Value = value;
	}

	public static implicit operator DataId(SystemDataId id)
	{
		return new DataId(id.Value);
	}

	public static bool IsSystemDataId(DataId dataId)
	{
		if (Start <= dataId)
		{
			return dataId <= End;
		}
		return false;
	}

	public static bool IsSystemDataId(SystemDataId id)
	{
		return true;
	}
}
