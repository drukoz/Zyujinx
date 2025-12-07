namespace LibHac.Ncm;

public readonly struct SystemAppletId
{
	public readonly ulong Value;

	public static SystemAppletId Start => new SystemAppletId(72057594037932032uL);

	public static SystemAppletId Qlaunch => new SystemAppletId(72057594037932032uL);

	public static SystemAppletId Auth => new SystemAppletId(72057594037932033uL);

	public static SystemAppletId Cabinet => new SystemAppletId(72057594037932034uL);

	public static SystemAppletId Controller => new SystemAppletId(72057594037932035uL);

	public static SystemAppletId DataErase => new SystemAppletId(72057594037932036uL);

	public static SystemAppletId Error => new SystemAppletId(72057594037932037uL);

	public static SystemAppletId NetConnect => new SystemAppletId(72057594037932038uL);

	public static SystemAppletId PlayerSelect => new SystemAppletId(72057594037932039uL);

	public static SystemAppletId Swkbd => new SystemAppletId(72057594037932040uL);

	public static SystemAppletId MiiEdit => new SystemAppletId(72057594037932041uL);

	public static SystemAppletId Web => new SystemAppletId(72057594037932042uL);

	public static SystemAppletId Shop => new SystemAppletId(72057594037932043uL);

	public static SystemAppletId OverlayDisp => new SystemAppletId(72057594037932044uL);

	public static SystemAppletId PhotoViewer => new SystemAppletId(72057594037932045uL);

	public static SystemAppletId Set => new SystemAppletId(72057594037932046uL);

	public static SystemAppletId OfflineWeb => new SystemAppletId(72057594037932047uL);

	public static SystemAppletId LoginShare => new SystemAppletId(72057594037932048uL);

	public static SystemAppletId WifiWebAuth => new SystemAppletId(72057594037932049uL);

	public static SystemAppletId Starter => new SystemAppletId(72057594037932050uL);

	public static SystemAppletId MyPage => new SystemAppletId(72057594037932051uL);

	public static SystemAppletId PlayReport => new SystemAppletId(72057594037932052uL);

	public static SystemAppletId MaintenanceMenu => new SystemAppletId(72057594037932053uL);

	public static SystemAppletId Gift => new SystemAppletId(72057594037932058uL);

	public static SystemAppletId DummyShop => new SystemAppletId(72057594037932059uL);

	public static SystemAppletId UserMigration => new SystemAppletId(72057594037932060uL);

	public static SystemAppletId Encounter => new SystemAppletId(72057594037932061uL);

	public static SystemAppletId Story => new SystemAppletId(72057594037932064uL);

	public static SystemAppletId End => new SystemAppletId(72057594037936127uL);

	public SystemAppletId(ulong value)
	{
		Value = value;
	}

	public static implicit operator ProgramId(SystemAppletId id)
	{
		return new ProgramId(id.Value);
	}

	public static bool IsSystemAppletId(ProgramId programId)
	{
		if (Start <= programId)
		{
			return programId <= End;
		}
		return false;
	}

	public static bool IsSystemAppletId(SystemAppletId id)
	{
		return true;
	}
}
