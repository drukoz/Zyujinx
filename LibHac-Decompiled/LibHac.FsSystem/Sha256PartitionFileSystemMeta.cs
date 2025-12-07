using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.FsSystem.Impl;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Reads the metadata for a <see cref="T:LibHac.FsSystem.Sha256PartitionFileSystem" />.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class Sha256PartitionFileSystemMeta : PartitionFileSystemMetaCore<Sha256PartitionFileSystemFormat, PartitionFileSystemFormat.PartitionFileSystemHeaderImpl, Sha256PartitionFileSystemFormat.PartitionEntry>
{
	public Result Initialize(IStorage baseStorage, MemoryResource allocator, global::System.ReadOnlySpan<byte> hash)
	{
		Result result = Initialize(baseStorage, allocator, hash, default(Optional<byte>));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result Initialize(IStorage baseStorage, MemoryResource allocator, global::System.ReadOnlySpan<byte> hash, Optional<byte> salt)
	{
		if (hash.Length != 32)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		Result result = PartitionFileSystemMetaCore<Sha256PartitionFileSystemFormat, PartitionFileSystemFormat.PartitionFileSystemHeaderImpl, Sha256PartitionFileSystemFormat.PartitionEntry>.QueryMetaDataSize(out MetaDataSize, baseStorage);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		DeallocateBuffer();
		Allocator = allocator;
		MetaDataBuffer = Allocator.Allocate(MetaDataSize);
		if (MetaDataBuffer.IsNull)
		{
			return ResultFs.AllocationMemoryFailedInPartitionFileSystemMetaB.Log();
		}
		global::System.Span<byte> span = MetaDataBuffer.Span.Slice(0, (int)MetaDataSize);
		result = baseStorage.Read(0L, span);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		global::System.Span<byte> span2 = stackalloc byte[32];
		Sha256Generator sha256Generator = new Sha256Generator();
		sha256Generator.Initialize();
		sha256Generator.Update(global::System.Span<byte>.op_Implicit(span));
		if (salt.HasValue)
		{
			sha256Generator.Update(SpanHelpers.AsReadOnlyByteSpan<byte>(ref salt.ValueRo));
		}
		sha256Generator.GetHash(span2);
		if (!CryptoUtil.IsSameBytes(hash, global::System.Span<byte>.op_Implicit(span2), hash.Length))
		{
			return ResultFs.Sha256PartitionHashVerificationFailed.Log();
		}
		HeaderBuffer = MetaDataBuffer.GetSegment(0, global::System.Runtime.CompilerServices.Unsafe.SizeOf<PartitionFileSystemFormat.PartitionFileSystemHeaderImpl>());
		global::System.Span<byte> span3 = HeaderBuffer.Span;
		ref PartitionFileSystemFormat.PartitionFileSystemHeaderImpl reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, PartitionFileSystemFormat.PartitionFileSystemHeaderImpl>(ref MemoryMarshal.GetReference<byte>(span3));
		if (!CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(span3), Sha256PartitionFileSystemFormat.VersionSignature, Sha256PartitionFileSystemFormat.VersionSignature.Length))
		{
			return Sha256PartitionFileSystemFormat.ResultSignatureVerificationFailed.Log();
		}
		int num = reference.EntryCount * global::System.Runtime.CompilerServices.Unsafe.SizeOf<Sha256PartitionFileSystemFormat.PartitionEntry>();
		if (MetaDataSize < global::System.Runtime.CompilerServices.Unsafe.SizeOf<PartitionFileSystemFormat.PartitionFileSystemHeaderImpl>() + num + reference.NameTableSize)
		{
			return ResultFs.InvalidSha256PartitionMetaDataSize.Log();
		}
		EntryBuffer = MetaDataBuffer.GetSegment(global::System.Runtime.CompilerServices.Unsafe.SizeOf<PartitionFileSystemFormat.PartitionFileSystemHeaderImpl>(), num);
		NameTableBuffer = MetaDataBuffer.GetSegment(global::System.Runtime.CompilerServices.Unsafe.SizeOf<PartitionFileSystemFormat.PartitionFileSystemHeaderImpl>() + num, reference.NameTableSize);
		IsInitialized = true;
		return Result.Success;
	}
}
