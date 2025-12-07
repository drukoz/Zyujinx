namespace LibHac.Ncm;

public readonly struct WebAppletId
{
	public readonly ulong Value;

	public static WebAppletId Web => new WebAppletId(LibraryAppletId.Web.Value);

	public static WebAppletId Shop => new WebAppletId(LibraryAppletId.Shop.Value);

	public static WebAppletId OfflineWeb => new WebAppletId(LibraryAppletId.OfflineWeb.Value);

	public static WebAppletId LoginShare => new WebAppletId(LibraryAppletId.LoginShare.Value);

	public static WebAppletId WifiWebAuth => new WebAppletId(LibraryAppletId.WifiWebAuth.Value);

	public WebAppletId(ulong value)
	{
		Value = value;
	}

	public static implicit operator LibraryAppletId(WebAppletId id)
	{
		return new LibraryAppletId(id.Value);
	}

	public static implicit operator SystemAppletId(WebAppletId id)
	{
		return new SystemAppletId(id.Value);
	}

	public static implicit operator ProgramId(WebAppletId id)
	{
		return new ProgramId(id.Value);
	}

	public static bool IsWebAppletId(ProgramId programId)
	{
		if (!(programId == Web) && !(programId == Shop) && !(programId == OfflineWeb) && !(programId == LoginShare))
		{
			return programId == WifiWebAuth;
		}
		return true;
	}

	public static bool IsWebAppletId(WebAppletId id)
	{
		return true;
	}
}
