namespace LibHac.Boot;

public struct Package1Pk11Header
{
	public static readonly uint ExpectedMagic = 825314128u;

	public uint Magic;

	public int WarmBootSize;

	public int WarmBootOffset;

	public int Reserved;

	public int BootloaderSize;

	public int BootloaderOffset;

	public int SecureMonitorSize;

	public int SecureMonitorOffset;
}
