using System;
using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSystem.Save;

public class IntegritySaveDataFileSystemDriver : ProxyFileSystemWithRetryingBufferAllocation
{
	private ValueSubStorage _baseStorage;

	private SdkRecursiveMutex _mutex;

	private IBufferManager _bufferManager;

	private FileSystemBufferManagerSet _bufferManagerSet;

	private IntegritySaveDataFileSystem _fileSystem;

	public IntegritySaveDataFileSystemDriver()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result QueryTotalSize(out long outSizeTotal, long sizeBlock, uint blockCount, uint version)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static IntegritySaveDataParameters SetUpSaveDataParameters(long blockSize, long dataSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(in ValueSubStorage saveFileStorage, long blockSize, uint blockCount, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, RandomDataGenerator encryptionKeyGenerator, uint minimumVersion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result ReadExtraData(out IntegritySaveDataFileSystem.ExtraData outExtraData, in ValueSubStorage saveFileStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(in ValueSubStorage saveFileStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public new void FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void ReadExtraData(out IntegritySaveDataFileSystem.ExtraData outExtraData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result WriteExtraData(in IntegritySaveDataFileSystem.ExtraData extraData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
