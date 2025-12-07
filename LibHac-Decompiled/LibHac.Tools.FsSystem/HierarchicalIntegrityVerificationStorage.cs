using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public class HierarchicalIntegrityVerificationStorage : IStorage
{
	private static readonly string[] SaltSources = new string[6] { "HierarchicalIntegrityVerificationStorage::Master", "HierarchicalIntegrityVerificationStorage::L1", "HierarchicalIntegrityVerificationStorage::L2", "HierarchicalIntegrityVerificationStorage::L3", "HierarchicalIntegrityVerificationStorage::L4", "HierarchicalIntegrityVerificationStorage::L5" };

	[field: CompilerGenerated]
	public IStorage[] Levels
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage DataLevel
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IntegrityCheckLevel IntegrityCheckLevel
	{
		[CompilerGenerated]
		get;
	}

	/// <summary>
	/// An array of the hash statuses of every block in each level.
	/// </summary>
	[field: CompilerGenerated]
	public Validity[][] LevelValidities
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

	[field: CompilerGenerated]
	private bool LeaveOpen
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IntegrityVerificationStorage[] IntegrityStorages
	{
		[CompilerGenerated]
		get;
	}

	public HierarchicalIntegrityVerificationStorage(IntegrityVerificationInfo[] levelInfo, IntegrityCheckLevel integrityCheckLevel, bool leaveOpen)
	{
		Levels = new IStorage[levelInfo.Length];
		IntegrityCheckLevel = integrityCheckLevel;
		LevelValidities = new Validity[levelInfo.Length - 1][];
		IntegrityStorages = new IntegrityVerificationStorage[levelInfo.Length - 1];
		Levels[0] = levelInfo[0].Data;
		for (int i = 1; i < Levels.Length; i++)
		{
			IntegrityVerificationStorage integrityVerificationStorage = new IntegrityVerificationStorage(levelInfo[i], Levels[i - 1], integrityCheckLevel, leaveOpen);
			integrityVerificationStorage.GetSize(out var size).ThrowIfFailure();
			int cacheSize = Math.Min((int)BitUtil.DivideUp<long>(size, (long)levelInfo[i].BlockSize), 4);
			Levels[i] = new CachedStorage(integrityVerificationStorage, cacheSize, leaveOpen);
			LevelValidities[i - 1] = integrityVerificationStorage.BlockValidities;
			IntegrityStorages[i - 1] = integrityVerificationStorage;
		}
		DataLevel = Levels[Levels.Length - 1];
		DataLevel.GetSize(out var size2).ThrowIfFailure();
		Length = size2;
		LeaveOpen = leaveOpen;
	}

	public HierarchicalIntegrityVerificationStorage(IvfcHeader header, IStorage masterHash, IStorage data, IntegrityStorageType type, IntegrityCheckLevel integrityCheckLevel, bool leaveOpen)
		: this(header, (global::System.Collections.Generic.IList<IStorage>)ToStorageList(header, masterHash, data, leaveOpen), type, integrityCheckLevel, leaveOpen)
	{
	}

	public HierarchicalIntegrityVerificationStorage(IvfcHeader header, global::System.Collections.Generic.IList<IStorage> levels, IntegrityStorageType type, IntegrityCheckLevel integrityCheckLevel, bool leaveOpen)
		: this(GetIvfcInfo(header, levels, type), integrityCheckLevel, leaveOpen)
	{
	}

	private static List<IStorage> ToStorageList(IvfcHeader header, IStorage masterHash, IStorage data, bool leaveOpen)
	{
		List<IStorage> obj = new List<IStorage>();
		obj.Add(masterHash);
		List<IStorage> val = obj;
		for (int i = 0; i < header.NumLevels - 1; i++)
		{
			IvfcLevelHeader ivfcLevelHeader = header.LevelHeaders[i];
			val.Add(data.Slice(ivfcLevelHeader.Offset, ivfcLevelHeader.Size, leaveOpen));
		}
		return val;
	}

	private static IntegrityVerificationInfo[] GetIvfcInfo(IvfcHeader ivfc, global::System.Collections.Generic.IList<IStorage> levels, IntegrityStorageType type)
	{
		IntegrityVerificationInfo[] array = new IntegrityVerificationInfo[ivfc.NumLevels];
		array[0] = new IntegrityVerificationInfo
		{
			Data = levels[0],
			BlockSize = 0
		};
		for (int i = 1; i < ivfc.NumLevels; i++)
		{
			array[i] = new IntegrityVerificationInfo
			{
				Data = levels[i],
				BlockSize = 1 << ivfc.LevelHeaders[i - 1].BlockSizePower,
				Salt = HMACSHA256.HashData(Encoding.ASCII.GetBytes(SaltSources[i - 1]), ivfc.SaltSource),
				Type = type
			};
		}
		return array;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return DataLevel.Read(offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return DataLevel.Write(offset, source);
	}

	public override Result Flush()
	{
		return DataLevel.Flush();
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForHierarchicalIntegrityVerificationStorage.Log();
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

	public override void Dispose()
	{
		if (!LeaveOpen)
		{
			DataLevel?.Dispose();
		}
		base.Dispose();
	}

	/// <summary>
	/// Checks the hashes of any unchecked blocks and returns the <see cref="T:LibHac.Common.Validity" /> of the data.
	/// </summary>
	/// <param name="returnOnError">If <see langword="true" />, return as soon as an invalid block is found.</param>
	/// <param name="logger">An optional <see cref="T:LibHac.Common.IProgressReport" /> for reporting progress.</param>
	/// <returns>The <see cref="T:LibHac.Common.Validity" /> of the data of the specified hash level.</returns>
	public Validity Validate(bool returnOnError, IProgressReport logger = null)
	{
		Validity[] array = LevelValidities[LevelValidities.Length - 1];
		IntegrityVerificationStorage integrityVerificationStorage = IntegrityStorages[IntegrityStorages.Length - 1];
		long num = integrityVerificationStorage.SectorSize;
		int num2 = (int)BitUtil.DivideUp<long>(Length, num);
		byte[] array2 = new byte[num];
		Validity result = Validity.Valid;
		logger?.SetTotal(num2);
		for (int i = 0; i < num2; i++)
		{
			if (array[i] == Validity.Unchecked)
			{
				integrityVerificationStorage.GetSize(out var size).ThrowIfFailure();
				int num3 = (int)Math.Min(size - num * i, (long)array2.Length);
				integrityVerificationStorage.Read(num * i, MemoryExtensions.AsSpan<byte>(array2, 0, num3), IntegrityCheckLevel.IgnoreOnInvalid);
			}
			if (array[i] == Validity.Invalid)
			{
				result = Validity.Invalid;
				if (returnOnError)
				{
					break;
				}
			}
			logger?.ReportAdd(1L);
		}
		logger?.SetTotal(0L);
		return result;
	}

	public void FsTrim()
	{
		IntegrityVerificationStorage[] integrityStorages = IntegrityStorages;
		for (int i = 0; i < integrityStorages.Length; i++)
		{
			integrityStorages[i].FsTrim();
		}
	}
}
