using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

public class SaveDataExporter : ISaveDataExporter, global::System.IDisposable
{
	private Box<SaveDataExtraData> _extraData;

	private SaveDataInfo _saveDataInfo;

	private ulong _pulledSize;

	private ulong _totalSize;

	private SharedRef<LibHac.Fs.Fsa.IFile> _saveDataFile;

	private ulong _currentFileOffset;

	private UniqueRef<Aes128GcmEncryptor> _initialDataEncryptor;

	private UniqueRef<Aes128GcmEncryptor> _encryptor;

	private uint _initialDataVersion;

	public SaveDataExporter(Box<SaveDataExtraData> extraData, in SaveDataInfo saveDataInfo, [In][RequiresLocation] ref SharedRef<LibHac.Fs.Fsa.IFile> saveDataFile, long fileSize, ref UniqueRef<Aes128GcmEncryptor> initialDataEncryptor, ref UniqueRef<Aes128GcmEncryptor> encryptor, uint initialDataVersion)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetSaveDataInfo(out SaveDataInfo outInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetRestSize(out ulong outRemainingSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Pull(out ulong outBytesRead, OutBuffer buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result PullInitialData(OutBuffer initialDataBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
