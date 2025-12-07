namespace LibHac.FsSystem;

public enum CompressionType : byte
{
	None = 0,
	Zeroed = 1,
	Lz4 = 3,
	Unknown = 4
}
