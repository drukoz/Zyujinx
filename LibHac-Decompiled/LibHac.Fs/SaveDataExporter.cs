using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs;

public class SaveDataExporter : global::System.IDisposable
{
	private SharedRef<ISaveDataExporter> _baseInterface;

	private SaveDataInfo _saveDataInfo;

	internal SaveDataExporter([In][RequiresLocation] ref SharedRef<ISaveDataExporter> exporter)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public ref readonly SaveDataInfo GetSaveDataInfo()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result PullInitialData(global::System.Span<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Pull(out ulong outPulledSize, global::System.Span<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetRestSize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
