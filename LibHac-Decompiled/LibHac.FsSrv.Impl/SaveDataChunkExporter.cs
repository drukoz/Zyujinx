using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

public class SaveDataChunkExporter : LibHac.FsSrv.Sf.ISaveDataChunkExporter, global::System.IDisposable
{
	private SharedRef<AesGcmSource> _aesGcmSource;

	private SharedRef<AesGcmSource.IEncryptor> _encryptor;

	private SaveDataDivisionExporter _parentExporter;

	private ushort _chunkId;

	private long _totalReadSize;

	private bool _isPullable;

	public SaveDataChunkExporter(SaveDataDivisionExporter parentExporter, ushort chunkId, [In][RequiresLocation] ref SharedRef<AesGcmSource.IEncryptor> encryptor, bool isPullable)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<LibHac.Fs.IStorage> baseStorage, bool isCompressed, in AesIv iv)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Pull(out ulong outBytesRead, OutBuffer buffer, ulong size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result PullCore(out ulong outReadSize, global::System.Span<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetRestRawDataSize(out long outRemainingSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetRestRawDataSizeCore(out long outRemainingSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
