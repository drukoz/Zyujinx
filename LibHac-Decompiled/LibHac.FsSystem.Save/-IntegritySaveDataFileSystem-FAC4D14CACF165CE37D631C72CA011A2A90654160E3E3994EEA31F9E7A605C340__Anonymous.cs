using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem.Save;

internal static class _003CIntegritySaveDataFileSystem_003EFAC4D14CACF165CE37D631C72CA011A2A90654160E3E3994EEA31F9E7A605C340__Anonymous
{
	public static Result GetHashAlgorithmTypeImpl(out HashAlgorithmType outType, in IntegritySaveDataFileSystem.FileSystemLayoutHeader header)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static HashAlgorithmType GetHashAlgorithmTypeImpl(uint version)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result CheckVersion(uint version)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsDataEncryptionEnabled(in IntegritySaveDataFileSystem.FileSystemLayoutHeader header)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsDataEncryptionEnabled(uint version)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result InitializeEncryptedStorage(ref ValueSubStorage outStorage, ref UniqueRef<IStorage> encryptionStorage, ref UniqueRef<IStorage> alignmentMatchingEncryptionStorage, in ValueSubStorage baseStorage, in IntegritySaveDataFileSystem.FileSystemLayoutHeader layoutHeader, global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, long blockSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
