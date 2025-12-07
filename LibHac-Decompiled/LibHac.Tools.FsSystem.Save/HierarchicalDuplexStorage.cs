using System;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class HierarchicalDuplexStorage : IStorage
{
	[field: CompilerGenerated]
	private DuplexStorage[] Layers
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private DuplexStorage DataLayer
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private long Length
	{
		[CompilerGenerated]
		get;
	}

	public HierarchicalDuplexStorage(DuplexFsLayerInfo[] layers, bool masterBit)
	{
		Layers = new DuplexStorage[layers.Length - 1];
		for (int i = 0; i < Layers.Length; i++)
		{
			IStorage bitmap = ((i != 0) ? Layers[i - 1] : (masterBit ? layers[0].DataB : layers[0].DataA));
			Layers[i] = new DuplexStorage(layers[i + 1].DataA, layers[i + 1].DataB, bitmap, layers[i + 1].Info.BlockSize);
		}
		DataLayer = Layers[Layers.Length - 1];
		DataLayer.GetSize(out var size).ThrowIfFailure();
		Length = size;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return DataLayer.Read(offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return DataLayer.Write(offset, source);
	}

	public override Result Flush()
	{
		return DataLayer.Flush();
	}

	public override Result SetSize(long size)
	{
		return ResultFs.NotImplemented.Log();
	}

	public override Result GetSize(out long size)
	{
		size = Length;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void FsTrim()
	{
		DuplexStorage[] layers = Layers;
		for (int i = 0; i < layers.Length; i++)
		{
			layers[i].FsTrim();
		}
	}
}
