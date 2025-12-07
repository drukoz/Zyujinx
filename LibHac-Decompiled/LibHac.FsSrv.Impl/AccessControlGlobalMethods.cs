namespace LibHac.FsSrv.Impl;

public static class AccessControlGlobalMethods
{
	public static void SetDebugFlagEnabled(this FileSystemServer fsSrv, bool isEnabled)
	{
		fsSrv.Globals.AccessControl.DebugFlag = isEnabled;
	}
}
