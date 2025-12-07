namespace LibHac.Fs;

public enum SaveDataState : byte
{
	Normal,
	Processing,
	State2,
	MarkedForDeletion,
	Extending,
	ImportSuspended
}
