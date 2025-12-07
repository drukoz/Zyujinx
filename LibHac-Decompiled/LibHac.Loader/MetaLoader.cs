using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.Loader;

public class MetaLoader
{
	private const int MetaCacheBufferSize = 32768;

	private readonly byte[] _npdmBuffer;

	private bool _isValid;

	public ulong ProgramId
	{
		get
		{
			GetNpdm(out var npdm).ThrowIfFailure();
			return npdm.Aci.ProgramId.Value;
		}
	}

	public string ProgramName
	{
		get
		{
			GetNpdm(out var npdm).ThrowIfFailure();
			return StringUtils.Utf8ZToString(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in npdm.Meta.ProgramName, 16));
		}
	}

	public bool IsProgram64Bit
	{
		get
		{
			GetNpdm(out var npdm).ThrowIfFailure();
			return (npdm.Meta.Flags & 1) != 0;
		}
	}

	public MetaLoader()
	{
		_npdmBuffer = new byte[32768];
	}

	public Result Load(global::System.ReadOnlySpan<byte> npdmBuffer)
	{
		_isValid = false;
		Npdm npdm;
		Result npdmFromBuffer = GetNpdmFromBuffer(out npdm, npdmBuffer);
		if (npdmFromBuffer.IsFailure())
		{
			return npdmFromBuffer.Miss();
		}
		npdmBuffer.CopyTo(global::System.Span<byte>.op_Implicit(_npdmBuffer));
		_isValid = true;
		return Result.Success;
	}

	public Result LoadFromFile(IFileSystem fileSystem, string path = "/main.npdm")
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		fileSystem.OpenFile(ref uniqueRef.Ref, path.ToU8Span(), OpenMode.Read).ThrowIfFailure();
		uniqueRef.Get.GetSize(out var size).ThrowIfFailure();
		global::System.Span<byte> span = global::System.Span<byte>.op_Implicit(new byte[size]);
		uniqueRef.Get.Read(out var _, 0L, span).ThrowIfFailure();
		return Load(global::System.Span<byte>.op_Implicit(span));
	}

	public Result LoadFromFile(HorizonClient hos, FileHandle file)
	{
		_isValid = false;
		Result fileSize = hos.Fs.GetFileSize(out var size, file);
		if (fileSize.IsFailure())
		{
			return fileSize.Miss();
		}
		if (size > 32768)
		{
			return ResultLoader.TooLargeMeta.Log();
		}
		fileSize = hos.Fs.ReadFile(file, 0L, MemoryExtensions.AsSpan<byte>(_npdmBuffer, 0, (int)size));
		if (fileSize.IsFailure())
		{
			return fileSize.Miss();
		}
		fileSize = GetNpdmFromBuffer(out var _, global::System.ReadOnlySpan<byte>.op_Implicit(_npdmBuffer));
		if (fileSize.IsFailure())
		{
			return fileSize.Miss();
		}
		_isValid = true;
		return Result.Success;
	}

	public Result GetNpdm(out Npdm npdm)
	{
		if (!_isValid)
		{
			npdm = default(Npdm);
			return ResultLoader.InvalidMeta.Log();
		}
		npdm = GetNpdmFromBufferUnsafe(global::System.ReadOnlySpan<byte>.op_Implicit(_npdmBuffer));
		return Result.Success;
	}

	public static Result GetNpdmFromBuffer(out Npdm npdm, global::System.ReadOnlySpan<byte> npdmBuffer)
	{
		npdm = default(Npdm);
		if (npdmBuffer.Length > 32768)
		{
			return ResultLoader.TooLargeMeta.Log();
		}
		Result result = ValidateMeta(npdmBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		ref Meta reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Meta>(ref MemoryMarshal.GetReference<byte>(npdmBuffer));
		global::System.ReadOnlySpan<byte> readOnlySpan = npdmBuffer.Slice(reference.AcidOffset, reference.AcidSize);
		global::System.ReadOnlySpan<byte> readOnlySpan2 = npdmBuffer.Slice(reference.AciOffset, reference.AciSize);
		ref AcidHeaderData reference2 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, AcidHeaderData>(ref MemoryMarshal.GetReference<byte>(readOnlySpan));
		ref AciHeader reference3 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, AciHeader>(ref MemoryMarshal.GetReference<byte>(readOnlySpan2));
		result = ValidateAcid(readOnlySpan);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = ValidateAci(readOnlySpan2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		npdm.Meta = ref reference;
		npdm.Acid = ref reference2;
		npdm.Aci = ref reference3;
		npdm.FsAccessControlDescriptor = readOnlySpan.Slice(reference2.FsAccessControlOffset, reference2.FsAccessControlSize);
		npdm.ServiceAccessControlDescriptor = readOnlySpan.Slice(reference2.ServiceAccessControlOffset, reference2.ServiceAccessControlSize);
		npdm.KernelCapabilityDescriptor = readOnlySpan.Slice(reference2.KernelCapabilityOffset, reference2.KernelCapabilitySize);
		npdm.FsAccessControlData = readOnlySpan2.Slice(reference3.FsAccessControlOffset, reference3.FsAccessControlSize);
		npdm.ServiceAccessControlData = readOnlySpan2.Slice(reference3.ServiceAccessControlOffset, reference3.ServiceAccessControlSize);
		npdm.KernelCapabilityData = readOnlySpan2.Slice(reference3.KernelCapabilityOffset, reference3.KernelCapabilitySize);
		return Result.Success;
	}

	private static Npdm GetNpdmFromBufferUnsafe(global::System.ReadOnlySpan<byte> npdmSpan)
	{
		ref byte reference = ref MemoryMarshal.GetReference<byte>(npdmSpan);
		Npdm result = default(Npdm);
		ref Meta reference2 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Meta>(ref reference);
		ref AcidHeaderData reference3 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, AcidHeaderData>(ref global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref reference, reference2.AcidOffset));
		ref AciHeader reference4 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, AciHeader>(ref global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref reference, reference2.AciOffset));
		result.Meta = ref reference2;
		result.Acid = ref reference3;
		result.Aci = ref reference4;
		result.FsAccessControlDescriptor = SpanHelpers.CreateReadOnlySpan(ref global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref global::System.Runtime.CompilerServices.Unsafe.As<AcidHeaderData, byte>(ref reference3), reference3.FsAccessControlOffset), reference3.FsAccessControlSize);
		result.ServiceAccessControlDescriptor = SpanHelpers.CreateReadOnlySpan(ref global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref global::System.Runtime.CompilerServices.Unsafe.As<AcidHeaderData, byte>(ref reference3), reference3.ServiceAccessControlOffset), reference3.ServiceAccessControlSize);
		result.KernelCapabilityDescriptor = SpanHelpers.CreateReadOnlySpan(ref global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref global::System.Runtime.CompilerServices.Unsafe.As<AcidHeaderData, byte>(ref reference3), reference3.KernelCapabilityOffset), reference3.KernelCapabilitySize);
		result.FsAccessControlData = SpanHelpers.CreateReadOnlySpan(ref global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref global::System.Runtime.CompilerServices.Unsafe.As<AciHeader, byte>(ref reference4), reference4.FsAccessControlOffset), reference4.FsAccessControlSize);
		result.ServiceAccessControlData = SpanHelpers.CreateReadOnlySpan(ref global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref global::System.Runtime.CompilerServices.Unsafe.As<AciHeader, byte>(ref reference4), reference4.ServiceAccessControlOffset), reference4.ServiceAccessControlSize);
		result.KernelCapabilityData = SpanHelpers.CreateReadOnlySpan(ref global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref global::System.Runtime.CompilerServices.Unsafe.As<AciHeader, byte>(ref reference4), reference4.KernelCapabilityOffset), reference4.KernelCapabilitySize);
		return result;
	}

	private static Result ValidateSubregion(int allowedStart, int allowedEnd, int start, int size, int minSize = 0)
	{
		if (size < minSize)
		{
			return ResultLoader.InvalidMeta.Log();
		}
		if (allowedStart > start)
		{
			return ResultLoader.InvalidMeta.Log();
		}
		if (start > allowedEnd)
		{
			return ResultLoader.InvalidMeta.Log();
		}
		if (start + size > allowedEnd)
		{
			return ResultLoader.InvalidMeta.Log();
		}
		return Result.Success;
	}

	private static Result ValidateMeta(global::System.ReadOnlySpan<byte> metaBuffer)
	{
		if (metaBuffer.Length < global::System.Runtime.CompilerServices.Unsafe.SizeOf<Meta>())
		{
			return ResultLoader.InvalidMeta.Log();
		}
		ref Meta reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Meta>(ref MemoryMarshal.GetReference<byte>(metaBuffer));
		if (reference.Magic != Meta.MagicValue)
		{
			return ResultLoader.InvalidMeta.Log();
		}
		uint num = 4294967232u;
		if ((reference.Flags & num) != 0)
		{
			return ResultLoader.InvalidMeta.Log();
		}
		Result result = ValidateSubregion(global::System.Runtime.CompilerServices.Unsafe.SizeOf<Meta>(), metaBuffer.Length, reference.AcidOffset, global::System.Runtime.CompilerServices.Unsafe.SizeOf<AcidHeaderData>());
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = ValidateSubregion(global::System.Runtime.CompilerServices.Unsafe.SizeOf<Meta>(), metaBuffer.Length, reference.AciOffset, global::System.Runtime.CompilerServices.Unsafe.SizeOf<AciHeader>());
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private static Result ValidateAcid(global::System.ReadOnlySpan<byte> acidBuffer)
	{
		if (acidBuffer.Length < global::System.Runtime.CompilerServices.Unsafe.SizeOf<AcidHeaderData>())
		{
			return ResultLoader.InvalidMeta.Log();
		}
		ref AcidHeaderData reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, AcidHeaderData>(ref MemoryMarshal.GetReference<byte>(acidBuffer));
		if (reference.Magic != AcidHeaderData.MagicValue)
		{
			return ResultLoader.InvalidMeta.Log();
		}
		Result result = ValidateSubregion(global::System.Runtime.CompilerServices.Unsafe.SizeOf<AcidHeaderData>(), acidBuffer.Length, reference.FsAccessControlOffset, reference.FsAccessControlSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = ValidateSubregion(global::System.Runtime.CompilerServices.Unsafe.SizeOf<AcidHeaderData>(), acidBuffer.Length, reference.ServiceAccessControlOffset, reference.ServiceAccessControlSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = ValidateSubregion(global::System.Runtime.CompilerServices.Unsafe.SizeOf<AcidHeaderData>(), acidBuffer.Length, reference.KernelCapabilityOffset, reference.KernelCapabilitySize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private static Result ValidateAci(global::System.ReadOnlySpan<byte> aciBuffer)
	{
		if (aciBuffer.Length < global::System.Runtime.CompilerServices.Unsafe.SizeOf<AciHeader>())
		{
			return ResultLoader.InvalidMeta.Log();
		}
		ref AciHeader reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, AciHeader>(ref MemoryMarshal.GetReference<byte>(aciBuffer));
		if (reference.Magic != AciHeader.MagicValue)
		{
			return ResultLoader.InvalidMeta.Log();
		}
		Result result = ValidateSubregion(global::System.Runtime.CompilerServices.Unsafe.SizeOf<AciHeader>(), aciBuffer.Length, reference.FsAccessControlOffset, reference.FsAccessControlSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = ValidateSubregion(global::System.Runtime.CompilerServices.Unsafe.SizeOf<AciHeader>(), aciBuffer.Length, reference.ServiceAccessControlOffset, reference.ServiceAccessControlSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = ValidateSubregion(global::System.Runtime.CompilerServices.Unsafe.SizeOf<AciHeader>(), aciBuffer.Length, reference.KernelCapabilityOffset, reference.KernelCapabilitySize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
