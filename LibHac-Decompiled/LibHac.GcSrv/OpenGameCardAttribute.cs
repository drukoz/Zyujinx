namespace LibHac.GcSrv;

/// <summary>
/// Specifies which mode the game card storage should be opened as.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public enum OpenGameCardAttribute : long
{
	ReadOnly,
	SecureReadOnly,
	WriteOnly
}
