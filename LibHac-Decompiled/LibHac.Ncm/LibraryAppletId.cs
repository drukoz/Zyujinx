namespace LibHac.Ncm;

public readonly struct LibraryAppletId
{
	public readonly ulong Value;

	public static LibraryAppletId Auth => new LibraryAppletId(SystemAppletId.Auth.Value);

	public static LibraryAppletId Controller => new LibraryAppletId(SystemAppletId.Controller.Value);

	public static LibraryAppletId Error => new LibraryAppletId(SystemAppletId.Error.Value);

	public static LibraryAppletId PlayerSelect => new LibraryAppletId(SystemAppletId.PlayerSelect.Value);

	public static LibraryAppletId Swkbd => new LibraryAppletId(SystemAppletId.Swkbd.Value);

	public static LibraryAppletId Web => new LibraryAppletId(SystemAppletId.Web.Value);

	public static LibraryAppletId Shop => new LibraryAppletId(SystemAppletId.Shop.Value);

	public static LibraryAppletId PhotoViewer => new LibraryAppletId(SystemAppletId.PhotoViewer.Value);

	public static LibraryAppletId OfflineWeb => new LibraryAppletId(SystemAppletId.OfflineWeb.Value);

	public static LibraryAppletId LoginShare => new LibraryAppletId(SystemAppletId.LoginShare.Value);

	public static LibraryAppletId WifiWebAuth => new LibraryAppletId(SystemAppletId.WifiWebAuth.Value);

	public static LibraryAppletId MyPage => new LibraryAppletId(SystemAppletId.MyPage.Value);

	public LibraryAppletId(ulong value)
	{
		Value = value;
	}

	public static implicit operator SystemAppletId(LibraryAppletId id)
	{
		return new SystemAppletId(id.Value);
	}

	public static implicit operator ProgramId(LibraryAppletId id)
	{
		return new ProgramId(id.Value);
	}

	public static bool IsLibraryAppletId(ProgramId programId)
	{
		if (!(programId == Auth) && !(programId == Controller) && !(programId == Error) && !(programId == PlayerSelect) && !(programId == Swkbd) && !(programId == Web) && !(programId == Shop) && !(programId == PhotoViewer) && !(programId == OfflineWeb) && !(programId == LoginShare) && !(programId == WifiWebAuth))
		{
			return programId == MyPage;
		}
		return true;
	}

	public static bool IsLibraryAppletId(LibraryAppletId id)
	{
		return true;
	}
}
