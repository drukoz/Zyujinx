using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

public class SaveDataChunkImporter : ISaveDataChunkImporter, global::System.IDisposable
{
	private AesMac _mac;

	private SharedRef<AesGcmSink> _sink;

	private SharedRef<AesGcmSink.IDecryptor> _decryptor;

	private SaveDataDivisionImporter _parentImporter;

	private ushort _chunkId;

	private bool _isImporterValid;

	public SaveDataChunkImporter(SaveDataDivisionImporter parentImporter, ushort chunkId, [In][RequiresLocation] ref SharedRef<AesGcmSink.IDecryptor> decryptor, in AesMac mac)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<IStorage> storage, long size, bool isCompressionEnabled, bool useLargeBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Push(global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
