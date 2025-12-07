using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class IntegrityVerificationStorage : SectorStorage
{
	private const int DigestSize = 32;

	private readonly IHash _hash = Sha256.CreateSha256Generator();

	private readonly object _locker = new object();

	[field: CompilerGenerated]
	private IStorage HashStorage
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

	[field: CompilerGenerated]
	public Validity[] BlockValidities
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private byte[] Salt
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IntegrityStorageType Type
	{
		[CompilerGenerated]
		get;
	}

	public IntegrityVerificationStorage(IntegrityVerificationInfo info, IStorage hashStorage, IntegrityCheckLevel integrityCheckLevel, bool leaveOpen)
		: base(info.Data, info.BlockSize, leaveOpen)
	{
		HashStorage = hashStorage;
		IntegrityCheckLevel = integrityCheckLevel;
		Salt = info.Salt;
		Type = info.Type;
		BlockValidities = new Validity[base.SectorCount];
	}

	private Result ReadImpl(long offset, global::System.Span<byte> destination, IntegrityCheckLevel integrityCheckLevel)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		int length = destination.Length;
		if (length < 0 || length > base.SectorSize)
		{
			throw new ArgumentOutOfRangeException("destination", "Length is invalid.");
		}
		long num = offset / base.SectorSize;
		if (BlockValidities[num] == Validity.Invalid && integrityCheckLevel == IntegrityCheckLevel.ErrorOnInvalid)
		{
			ThrowHelper.ThrowResult(ResultFs.NonRealDataVerificationFailed.Value, "Hash error!");
		}
		bool flag = integrityCheckLevel != 0 && BlockValidities[num] == Validity.Unchecked;
		if (Type != 0 && !flag)
		{
			base.BaseStorage.Read(offset, destination);
			return Result.Success;
		}
		global::System.Span<byte> span = stackalloc byte[32];
		long offset2 = num * 32;
		HashStorage.Read(offset2, span);
		if (Type == IntegrityStorageType.Save)
		{
			if (span.IsZeros())
			{
				destination.Clear();
				BlockValidities[num] = Validity.Valid;
				return Result.Success;
			}
			if (!flag)
			{
				base.BaseStorage.Read(offset, destination);
				return Result.Success;
			}
		}
		byte[] array = ArrayPool<byte>.Shared.Rent(base.SectorSize);
		try
		{
			base.BaseStorage.Read(offset, destination);
			destination.CopyTo(global::System.Span<byte>.op_Implicit(array));
			if (BlockValidities[num] != 0)
			{
				return Result.Success;
			}
			int count = base.SectorSize;
			if (length < base.SectorSize)
			{
				global::System.Array.Clear((global::System.Array)array, length, base.SectorSize - length);
				if (Type == IntegrityStorageType.PartitionFs)
				{
					count = length;
				}
			}
			byte[] array2 = DoHash(array, 0, count);
			Validity validity = ((!Utilities.SpansEqual<byte>(span, global::System.Span<byte>.op_Implicit(array2))) ? Validity.Invalid : Validity.Valid);
			BlockValidities[num] = validity;
			if (validity == Validity.Invalid && integrityCheckLevel == IntegrityCheckLevel.ErrorOnInvalid)
			{
				ThrowHelper.ThrowResult(ResultFs.NonRealDataVerificationFailed.Value, "Hash error!");
			}
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(array, false);
		}
		return Result.Success;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return ReadImpl(offset, destination, IntegrityCheckLevel);
	}

	public Result Read(long offset, global::System.Span<byte> destination, IntegrityCheckLevel integrityCheckLevel)
	{
		return ReadImpl(offset, destination, integrityCheckLevel);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		long num = offset / base.SectorSize;
		long offset2 = num * 32;
		long size;
		Result size2 = GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		int count = (int)Math.Min((long)source.Length, size - offset);
		byte[] array = ArrayPool<byte>.Shared.Rent(base.SectorSize);
		try
		{
			source.CopyTo(global::System.Span<byte>.op_Implicit(array));
			byte[] array2 = DoHash(array, 0, count);
			if (Type == IntegrityStorageType.Save && source.IsZeros())
			{
				global::System.Array.Clear((global::System.Array)array2, 0, 32);
			}
			base.BaseStorage.Write(offset, source);
			HashStorage.Write(offset2, global::System.ReadOnlySpan<byte>.op_Implicit(array2));
			BlockValidities[num] = Validity.Unchecked;
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(array, false);
		}
		return Result.Success;
	}

	private byte[] DoHash(byte[] buffer, int offset, int count)
	{
		lock (_locker)
		{
			_hash.Initialize();
			if (Type == IntegrityStorageType.Save)
			{
				_hash.Update(global::System.ReadOnlySpan<byte>.op_Implicit(Salt));
			}
			_hash.Update(global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(buffer, offset, count)));
			byte[] array = new byte[32];
			_hash.GetHash(global::System.Span<byte>.op_Implicit(array));
			if (Type == IntegrityStorageType.Save)
			{
				array[31] |= 128;
			}
			return array;
		}
	}

	public override Result Flush()
	{
		Result result = HashStorage.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return base.Flush();
	}

	public void FsTrim()
	{
		if (Type != 0)
		{
			return;
		}
		global::System.Span<byte> span = stackalloc byte[32];
		for (int i = 0; i < base.SectorCount; i++)
		{
			long offset = i * 32;
			HashStorage.Read(offset, span).ThrowIfFailure();
			if (span.IsZeros())
			{
				int num = i * base.SectorSize;
				base.BaseStorage.Fill(0, num, base.SectorSize);
			}
		}
	}
}
