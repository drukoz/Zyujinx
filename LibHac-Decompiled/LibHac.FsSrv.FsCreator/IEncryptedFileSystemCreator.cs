using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.FsCreator;

public interface IEncryptedFileSystemCreator
{
	public enum KeyId
	{
		Save,
		Content,
		CustomStorage
	}

	Result Create(ref SharedRef<IFileSystem> outEncryptedFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, KeyId idIndex, in EncryptionSeed encryptionSeed);
}
