namespace LibHac.Fs.Fsa;

public enum QueryId
{
	/// <summary>
	/// Turns a folder in a <see cref="T:LibHac.FsSystem.ConcatenationFileSystem" /> into a concatenation file by
	/// setting the directory's archive flag.
	/// </summary>
	SetConcatenationFileAttribute,
	UpdateMac,
	IsSignedSystemPartition,
	QueryUnpreparedFileInformation
}
