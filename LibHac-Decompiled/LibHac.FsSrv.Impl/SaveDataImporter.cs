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

public class SaveDataImporter : ISaveDataImporter, global::System.IDisposable
{
	private SharedRef<ISaveDataTransferCoreInterface> _transferInterface;

	private SaveDataInfo _saveDataInfo;

	private bool _isFinished;

	private ulong _pushedSize;

	private ulong _totalSize;

	private SharedRef<LibHac.Fs.Fsa.IFile> _saveDataFile;

	private ulong _currentFileOffset;

	private UniqueRef<Aes128GcmDecryptor> _decryptor;

	private AesMac _expectedMac;

	private UniqueRef<SaveDataMacUpdater> _macUpdater;

	public SaveDataImporter([In][RequiresLocation] ref SharedRef<ISaveDataTransferCoreInterface> transferInterface, in SaveDataInfo saveDataInfo, [In][RequiresLocation] ref SharedRef<LibHac.Fs.Fsa.IFile> file, long fileSize, ref UniqueRef<SaveDataMacUpdater> macUpdater, ref UniqueRef<Aes128GcmDecryptor> decryptor)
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

	public Result Push(InBuffer buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FinalizeImport()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
