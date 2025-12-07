using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Common.Keys;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Kernel;
using LibHac.Tools.FsSystem;

namespace LibHac.Boot;

/// <summary>
/// Parses a package2 file and opens the payloads within.
/// </summary>
public class Package2StorageReader : global::System.IDisposable
{
	private const int KernelPayloadIndex = 0;

	private const int IniPayloadIndex = 1;

	private SharedRef<IStorage> _storage;

	private Package2Header _header;

	private KeySet _keySet;

	private LibHac.Crypto.AesKey _key;

	public ref readonly Package2Header Header => ref _header;

	public void Dispose()
	{
		_storage.Destroy();
	}

	/// <summary>
	/// Initializes the <see cref="T:LibHac.Boot.Package2StorageReader" />.
	/// </summary>
	/// <param name="keySet">The keyset to use for decrypting the package.</param>
	/// <param name="storage">An <see cref="T:LibHac.Fs.IStorage" /> of the encrypted package2.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result Initialize(KeySet keySet, [In][RequiresLocation] ref SharedRef<IStorage> storage)
	{
		Result result = storage.Get.Read(0L, SpanHelpers.AsByteSpan(ref _header));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_key = keySet.Package2Keys[(int)_header.Meta.GetKeyGeneration()];
		DecryptHeader(_key, ref _header.Meta, ref _header.Meta);
		_storage.SetByCopy(ref storage);
		_keySet = keySet;
		return Result.Success;
	}

	/// <summary>
	/// Opens a decrypted <see cref="T:LibHac.Fs.IStorage" /> of one of the payloads in the package.
	/// </summary>
	/// <param name="outPayloadStorage">If the method returns successfully, contains an <see cref="T:LibHac.Fs.IStorage" />
	/// of the specified payload.</param>
	/// <param name="index">The index of the payload to get. Must be less than <see cref="F:LibHac.Boot.Package2Header.PayloadCount" /></param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result OpenPayload(ref UniqueRef<IStorage> outPayloadStorage, int index)
	{
		if ((uint)index >= 3u)
		{
			return ResultLibHac.ArgumentOutOfRange.Log();
		}
		int payloadFileOffset = _header.Meta.GetPayloadFileOffset(index);
		int num = (int)_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<uint>, uint>(ref _header.Meta.PayloadSizes, 3)[index];
		SubStorage subStorage = new SubStorage(ref _storage, payloadFileOffset, num);
		if (num == 0)
		{
			outPayloadStorage.Reset(subStorage);
			return Result.Success;
		}
		byte[] counter = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<Array16<byte>>, Array16<byte>>(ref _header.Meta.PayloadIvs, 3)[index], 16).ToArray();
		outPayloadStorage.Reset(new CachedStorage(new Aes128CtrStorage(subStorage, _key.DataRo.ToArray(), counter, leaveOpen: true), 16384, 1, leaveOpen: true));
		return Result.Success;
	}

	/// <summary>
	/// Opens an <see cref="T:LibHac.Fs.IStorage" /> of the kernel payload.
	/// </summary>
	/// <param name="outKernelStorage">If the method returns successfully, contains an <see cref="T:LibHac.Fs.IStorage" />
	/// of the kernel payload.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result OpenKernel(ref UniqueRef<IStorage> outKernelStorage)
	{
		return OpenPayload(ref outKernelStorage, 0);
	}

	/// <summary>
	/// Opens an <see cref="T:LibHac.Fs.IStorage" /> of the initial process binary. If the binary is embedded in
	/// the kernel, this method will attempt to locate and return the embedded binary.
	/// </summary>
	/// <param name="outIniStorage">If the method returns successfully, contains an <see cref="T:LibHac.Fs.IStorage" />
	/// of the initial process binary.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result OpenIni(ref UniqueRef<IStorage> outIniStorage)
	{
		if (HasIniPayload())
		{
			return OpenPayload(ref outIniStorage, 1);
		}
		using UniqueRef<IStorage> uniqueRef = default(UniqueRef<IStorage>);
		Result result = OpenKernel(ref uniqueRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!IniExtract.TryGetIni1Offset(out var offset, out var size, uniqueRef.Get))
		{
			return ResultLibHac.NotImplemented.Log();
		}
		outIniStorage.Reset(new SubStorage(uniqueRef.Release(), offset, size));
		return Result.Success;
	}

	/// <summary>
	/// Verifies the signature, metadata and payloads in the package.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result Verify()
	{
		Result result = VerifySignature();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = VerifyMeta();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return VerifyPayloads();
	}

	/// <summary>
	/// Verifies the signature of the package.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.
	/// <see cref="P:LibHac.Result.Success" /> if the signature is valid.</returns>
	public Result VerifySignature()
	{
		Package2Meta reference = default(Package2Meta);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Package2Meta>(ref reference);
		global::System.Span<byte> span = SpanHelpers.AsByteSpan(ref reference);
		Result result = _storage.Get.Read(256L, span);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return _header.VerifySignature(global::System.ReadOnlySpan<byte>.op_Implicit(_keySet.Package2SigningKeyParams.Modulus), global::System.Span<byte>.op_Implicit(span));
	}

	/// <summary>
	/// Verifies the package metadata.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.
	/// <see cref="P:LibHac.Result.Success" /> if the metadata is valid.</returns>
	public Result VerifyMeta()
	{
		return _header.Meta.Verify();
	}

	/// <summary>
	/// Verifies the hashes of all the payloads in the metadata.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.
	/// <see cref="P:LibHac.Result.Success" /> if all the hashes are valid.</returns>
	public Result VerifyPayloads()
	{
		RentedArray<byte> rentedArray = new RentedArray<byte>(65536);
		try
		{
			byte[] array = rentedArray.Array;
			Buffer32 value = default(Buffer32);
			Sha256Generator sha256Generator = new Sha256Generator();
			for (int i = 0; i < 3; i++)
			{
				if (_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<uint>, uint>(ref _header.Meta.PayloadSizes, 3)[i] == 0)
				{
					continue;
				}
				int payloadFileOffset = _header.Meta.GetPayloadFileOffset(i);
				int num = (int)_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<uint>, uint>(ref _header.Meta.PayloadSizes, 3)[i];
				SubStorage subStorage = new SubStorage(ref _storage, payloadFileOffset, num);
				payloadFileOffset = 0;
				sha256Generator.Initialize();
				while (num > 0)
				{
					int num2 = Math.Min(array.Length, num);
					global::System.Span<byte> span = MemoryExtensions.AsSpan<byte>(array, 0, num2);
					Result result = subStorage.Read(payloadFileOffset, span);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					sha256Generator.Update(global::System.Span<byte>.op_Implicit(span));
					payloadFileOffset += num2;
					num -= num2;
				}
				sha256Generator.GetHash(value);
				if (!CryptoUtil.IsSameBytes(value, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<Array32<byte>>, Array32<byte>>(ref _header.Meta.PayloadHashes, 3)[i], 32), 32))
				{
					return ResultLibHac.InvalidPackage2PayloadCorrupted.Log();
				}
			}
		}
		finally
		{
			rentedArray.Dispose();
		}
		return Result.Success;
	}

	/// <summary>
	/// Opens a decrypted <see cref="T:LibHac.Fs.IStorage" /> of the entire package.
	/// </summary>
	/// <param name="outPackageStorage">If the method returns successfully, contains a decrypted
	/// <see cref="T:LibHac.Fs.IStorage" /> of the package.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result OpenDecryptedPackage(ref UniqueRef<IStorage> outPackageStorage)
	{
		List<IStorage> val = new List<IStorage>(4);
		int num = 256 + global::System.Runtime.CompilerServices.Unsafe.SizeOf<Array16<byte>>();
		int num2 = global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package2Header>() - num;
		val.Add((IStorage)new SubStorage(ref _storage, 0L, num));
		SubStorage baseStorage = new SubStorage(ref _storage, num, num2);
		byte[] array = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _header.Meta.HeaderIv, 16).ToArray();
		Utilities.IncrementByteArray(array);
		val.Add((IStorage)new CachedStorage(new Aes128CtrStorage(baseStorage, _key.DataRo.ToArray(), array, leaveOpen: true), 256, 1, leaveOpen: true));
		for (int i = 0; i < 3; i++)
		{
			if (_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<uint>, uint>(ref _header.Meta.PayloadSizes, 3)[i] == 0)
			{
				continue;
			}
			using UniqueRef<IStorage> uniqueRef = default(UniqueRef<IStorage>);
			Result result = OpenPayload(ref uniqueRef.Ref, i);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			val.Add(uniqueRef.Release());
		}
		outPackageStorage.Reset(new ConcatenationStorage((global::System.Collections.Generic.IList<IStorage>)val, leaveOpen: true));
		return Result.Success;
	}

	private void DecryptHeader(global::System.ReadOnlySpan<byte> key, ref Package2Meta source, ref Package2Meta dest)
	{
		Array16<byte> buffer = source.HeaderIv;
		Aes.DecryptCtr128(global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref source)), SpanHelpers.AsByteSpan(ref dest), key, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in buffer, 16));
		dest.HeaderIv = buffer;
	}

	private bool HasIniPayload()
	{
		return _003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array3<uint>, uint>(ref _header.Meta.PayloadSizes, 1) != 0;
	}
}
