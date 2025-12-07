using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Common.Keys;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.FsSystem;

namespace LibHac.FsSrv.FsCreator;

public class EncryptedFileSystemCreator : IEncryptedFileSystemCreator
{
	[field: CompilerGenerated]
	private KeySet KeySet
	{
		[CompilerGenerated]
		get;
	}

	public EncryptedFileSystemCreator(KeySet keySet)
	{
		KeySet = keySet;
	}

	public Result Create(ref SharedRef<IFileSystem> outEncryptedFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, IEncryptedFileSystemCreator.KeyId idIndex, in EncryptionSeed encryptionSeed)
	{
		if (idIndex < IEncryptedFileSystemCreator.KeyId.Save || idIndex > IEncryptedFileSystemCreator.KeyId.CustomStorage)
		{
			return ResultFs.InvalidArgument.Log();
		}
		KeySet.SetSdSeed(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in encryptionSeed.Value, 16));
		using SharedRef<AesXtsFileSystem> sharedRef = new SharedRef<AesXtsFileSystem>(new AesXtsFileSystem(ref baseFileSystem, KeySet.SdCardEncryptionKeys[(int)idIndex].DataRo.ToArray(), 16384));
		outEncryptedFileSystem.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	Result IEncryptedFileSystemCreator.Create(ref SharedRef<IFileSystem> outEncryptedFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, IEncryptedFileSystemCreator.KeyId idIndex, in EncryptionSeed encryptionSeed)
	{
		return Create(ref outEncryptedFileSystem, ref baseFileSystem, idIndex, in encryptionSeed);
	}
}
