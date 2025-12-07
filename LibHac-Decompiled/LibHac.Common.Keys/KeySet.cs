using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using LibHac.Boot;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.FsSrv;
using LibHac.Util;

namespace LibHac.Common.Keys;

public class KeySet
{
	public enum Mode
	{
		Dev,
		Prod
	}

	private struct RsaSigningKeyParameters
	{
		public Optional<Array2<RSAParameters>> NcaHeaderSigningKeys;

		public Optional<Array2<RSAParameters>> AcidSigningKeys;

		public Optional<RSAParameters> Package2SigningKey;
	}

	private struct RsaKeyParameters
	{
		public Optional<RSAParameters> BetaNca0KeyAreaKey;

		public Optional<RSAParameters> ETicketRsaKey;
	}

	/// <summary>
	/// The number of keyblobs that were used for &lt; 6.2.0 crypto
	/// </summary>
	internal const int UsedKeyBlobCount = 6;

	internal const int SdCardKeyIdCount = 3;

	internal const int KeyRevisionCount = 32;

	internal const int TsecSecretCount = 64;

	internal const int MarikoAesClassKeyCount = 12;

	/// <summary>
	/// The number of slots reserved for current and future TSEC FW revisions.
	/// 8 was semi-arbitrarily chosen because there are only 3 FW revisions used for &gt;= 6.2.0 crypto as of Jan 2023,
	/// and it's unlikely that many more will be issued.
	/// </summary>
	internal const int TsecKeyRevisionCount = 8;

	private AllKeys _keys;

	private Mode _mode = Mode.Prod;

	private RsaSigningKeyParameters _rsaSigningKeyParamsDev;

	private RsaSigningKeyParameters _rsaSigningKeyParamsProd;

	private RsaKeyParameters _rsaKeyParams;

	public ref AllKeys KeyStruct => ref _keys;

	public Mode CurrentMode => _mode;

	private ref TsecSecrets Secrets => ref _keys.TsecSecrets;

	private ref RootKeys RootKeys
	{
		get
		{
			if (_mode != 0)
			{
				return ref _keys.RootKeysProd;
			}
			return ref _keys.RootKeysDev;
		}
	}

	private ref StoredKeys StoredKeys
	{
		get
		{
			if (_mode != 0)
			{
				return ref _keys.StoredKeysProd;
			}
			return ref _keys.StoredKeysDev;
		}
	}

	private ref DerivedKeys DerivedKeys
	{
		get
		{
			if (_mode != 0)
			{
				return ref _keys.DerivedKeysProd;
			}
			return ref _keys.DerivedKeysDev;
		}
	}

	private ref DerivedDeviceKeys DerivedDeviceKeys
	{
		get
		{
			if (_mode != 0)
			{
				return ref _keys.DerivedDeviceKeysProd;
			}
			return ref _keys.DerivedDeviceKeysDev;
		}
	}

	private ref RsaSigningKeys RsaSigningKeys
	{
		get
		{
			if (_mode != 0)
			{
				return ref _keys.RsaSigningKeysProd;
			}
			return ref _keys.RsaSigningKeysDev;
		}
	}

	private ref RsaKeys RsaKeys => ref _keys.RsaKeys;

	private ref DeviceRsaKeys DeviceRsaKeys => ref _keys.DeviceRsaKeys;

	private ref RsaSigningKeyParameters RsaSigningKeyParams
	{
		get
		{
			if (_mode != 0)
			{
				return ref _rsaSigningKeyParamsProd;
			}
			return ref _rsaSigningKeyParamsDev;
		}
	}

	[field: CompilerGenerated]
	public ExternalKeySet ExternalKeySet
	{
		[CompilerGenerated]
		get;
	} = new ExternalKeySet();


	public global::System.Span<AesKey> MarikoAesClassKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array12<AesKey>, AesKey>(ref RootKeys.MarikoAesClassKeys, 12);

	public ref AesKey MarikoKek => ref RootKeys.MarikoKek;

	public ref AesKey MarikoBek => ref RootKeys.MarikoBek;

	public global::System.Span<KeyBlob> KeyBlobs => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<KeyBlob>, KeyBlob>(ref RootKeys.KeyBlobs, 32);

	public global::System.Span<AesKey> KeyBlobKeySources => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref _keys.KeySeeds.KeyBlobKeySources, 32);

	public ref AesKey KeyBlobMacKeySource => ref _keys.KeySeeds.KeyBlobMacKeySource;

	public global::System.Span<AesKey> TsecSecrets => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array64<AesKey>, AesKey>(ref Secrets.Secrets, 64);

	public global::System.Span<AesKey> TsecRootKeks => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array8<AesKey>, AesKey>(ref RootKeys.TsecRootKeks, 8);

	public global::System.Span<AesKey> Package1MacKeks => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array8<AesKey>, AesKey>(ref RootKeys.Package1MacKeks, 8);

	public global::System.Span<AesKey> Package1Keks => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array8<AesKey>, AesKey>(ref RootKeys.Package1Keks, 8);

	public global::System.Span<AesKey> TsecAuthSignatures => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array8<AesKey>, AesKey>(ref _keys.KeySeeds.TsecAuthSignatures, 8);

	public global::System.Span<AesKey> TsecRootKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array8<AesKey>, AesKey>(ref RootKeys.TsecRootKeys, 8);

	public global::System.Span<AesKey> MasterKekSources => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref _keys.KeySeeds.MasterKekSources, 32);

	public global::System.Span<AesKey> GcTitleKeyKeks => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<AesKey>, AesKey>(ref RootKeys.GcTitleKeyKeks, 16);

	public global::System.Span<AesKey> MarikoMasterKekSources
	{
		get
		{
			if (_mode != 0)
			{
				return _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref _keys.KeySeeds.MarikoMasterKekSources, 32);
			}
			return _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref _keys.KeySeeds.MarikoMasterKekSourcesDev, 32);
		}
	}

	public global::System.Span<AesKey> MasterKeks => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref DerivedKeys.MasterKeks, 32);

	public ref AesKey MasterKeySource => ref _keys.KeySeeds.MasterKeySource;

	public global::System.Span<AesKey> MasterKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref DerivedKeys.MasterKeys, 32);

	public global::System.Span<AesKey> Package1MacKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref DerivedKeys.Package1MacKeys, 32);

	public global::System.Span<AesKey> Package1Keys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref DerivedKeys.Package1Keys, 32);

	public global::System.Span<AesKey> Package2Keys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref DerivedKeys.Package2Keys, 32);

	public ref AesKey Package2KeySource => ref _keys.KeySeeds.Package2KeySource;

	public ref AesKey PerConsoleKeySource => ref _keys.KeySeeds.PerConsoleKeySource;

	public ref AesKey RetailSpecificAesKeySource => ref _keys.KeySeeds.RetailSpecificAesKeySource;

	public ref AesKey BisKekSource => ref _keys.KeySeeds.BisKekSource;

	public global::System.Span<AesXtsKey> BisKeySources => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<AesXtsKey>, AesXtsKey>(ref _keys.KeySeeds.BisKeySources, 4);

	public ref AesKey AesKekGenerationSource => ref _keys.KeySeeds.AesKekGenerationSource;

	public ref AesKey AesKeyGenerationSource => ref _keys.KeySeeds.AesKeyGenerationSource;

	public ref AesKey KeyAreaKeyApplicationSource => ref _keys.KeySeeds.KeyAreaKeyApplicationSource;

	public ref AesKey KeyAreaKeyOceanSource => ref _keys.KeySeeds.KeyAreaKeyOceanSource;

	public ref AesKey KeyAreaKeySystemSource => ref _keys.KeySeeds.KeyAreaKeySystemSource;

	public ref AesKey TitleKekSource => ref _keys.KeySeeds.TitleKekSource;

	public ref AesKey HeaderKekSource => ref _keys.KeySeeds.HeaderKekSource;

	public ref AesKey SdCardKekSource => ref _keys.KeySeeds.SdCardKekSource;

	public global::System.Span<AesXtsKey> SdCardKeySources => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<AesXtsKey>, AesXtsKey>(ref _keys.KeySeeds.SdCardKeySources, 3);

	public ref AesKey DeviceUniqueSaveMacKekSource => ref _keys.KeySeeds.DeviceUniqueSaveMacKekSource;

	public global::System.Span<AesKey> DeviceUniqueSaveMacKeySources => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<AesKey>, AesKey>(ref _keys.KeySeeds.DeviceUniqueSaveMacKeySources, 2);

	public ref AesKey SeedUniqueSaveMacKekSource => ref _keys.KeySeeds.SeedUniqueSaveMacKekSource;

	public ref AesKey SeedUniqueSaveMacKeySource => ref _keys.KeySeeds.SeedUniqueSaveMacKeySource;

	public ref AesXtsKey HeaderKeySource => ref _keys.KeySeeds.HeaderKeySource;

	public ref AesXtsKey HeaderKey => ref DerivedKeys.HeaderKey;

	public global::System.Span<AesKey> TitleKeks => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref DerivedKeys.TitleKeks, 32);

	public global::System.Span<Array3<AesKey>> KeyAreaKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<Array3<AesKey>>, Array3<AesKey>>(ref DerivedKeys.KeyAreaKeys, 32);

	public ref AesKey XciHeaderKey => ref StoredKeys.XciHeaderKey;

	public ref AesKey ETicketRsaKek => ref DerivedKeys.ETicketRsaKek;

	public ref AesKey SslRsaKek => ref DerivedKeys.SslRsaKek;

	public ref AesKey SecureBootKey => ref _keys.DeviceKeys.SecureBootKey;

	public ref AesKey TsecKey => ref _keys.DeviceKeys.TsecKey;

	public ref AesKey SdCardEncryptionSeed => ref _keys.DeviceKeys.SdCardEncryptionSeed;

	public global::System.Span<EncryptedKeyBlob> EncryptedKeyBlobs => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<EncryptedKeyBlob>, EncryptedKeyBlob>(ref _keys.DeviceKeys.EncryptedKeyBlobs, 32);

	public global::System.Span<AesKey> KeyBlobKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref DerivedDeviceKeys.KeyBlobKeys, 32);

	public global::System.Span<AesKey> KeyBlobMacKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<AesKey>, AesKey>(ref DerivedDeviceKeys.KeyBlobMacKeys, 32);

	public ref AesKey DeviceKey => ref DerivedDeviceKeys.DeviceKey;

	public global::System.Span<AesXtsKey> BisKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<AesXtsKey>, AesXtsKey>(ref DerivedDeviceKeys.BisKeys, 4);

	public global::System.Span<AesKey> DeviceUniqueSaveMacKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<AesKey>, AesKey>(ref DerivedDeviceKeys.DeviceUniqueSaveMacKeys, 2);

	public ref AesKey SeedUniqueSaveMacKey => ref DerivedDeviceKeys.SeedUniqueSaveMacKey;

	public global::System.Span<AesXtsKey> SdCardEncryptionKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<AesXtsKey>, AesXtsKey>(ref DerivedDeviceKeys.SdCardEncryptionKeys, 3);

	public global::System.Span<RsaKey> NcaHeaderSigningKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<RsaKey>, RsaKey>(ref RsaSigningKeys.NcaHeaderSigningKeys, 2);

	public global::System.Span<RsaKey> AcidSigningKeys => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<RsaKey>, RsaKey>(ref RsaSigningKeys.AcidSigningKeys, 2);

	public ref RsaKey Package2SigningKey => ref RsaSigningKeys.Package2SigningKey;

	public ref RsaFullKey BetaNca0KeyAreaKey => ref RsaKeys.BetaNca0KeyAreaKey;

	public ref RsaKeyPair ETicketRsaKey => ref DeviceRsaKeys.ETicketRsaKey;

	public global::System.Span<RSAParameters> NcaHeaderSigningKeyParams
	{
		get
		{
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			//IL_0067: Unknown result type (might be due to invalid IL or missing references)
			ref Optional<Array2<RSAParameters>> ncaHeaderSigningKeys = ref RsaSigningKeyParams.NcaHeaderSigningKeys;
			if (!ncaHeaderSigningKeys.HasValue)
			{
				ncaHeaderSigningKeys.Set(default(Array2<RSAParameters>));
				_003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<RSAParameters>, RSAParameters>(ref ncaHeaderSigningKeys.Value) = CreateRsaParameters(ref NcaHeaderSigningKeys[0]);
				_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array2<RSAParameters>, RSAParameters>(ref ncaHeaderSigningKeys.Value, 1) = CreateRsaParameters(ref NcaHeaderSigningKeys[1]);
			}
			return _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<RSAParameters>, RSAParameters>(ref ncaHeaderSigningKeys.Value, 2);
		}
	}

	public global::System.Span<RSAParameters> AcidSigningKeyParams
	{
		get
		{
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			//IL_0067: Unknown result type (might be due to invalid IL or missing references)
			ref Optional<Array2<RSAParameters>> acidSigningKeys = ref RsaSigningKeyParams.AcidSigningKeys;
			if (!acidSigningKeys.HasValue)
			{
				acidSigningKeys.Set(default(Array2<RSAParameters>));
				_003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array2<RSAParameters>, RSAParameters>(ref acidSigningKeys.Value) = CreateRsaParameters(ref AcidSigningKeys[0]);
				_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array2<RSAParameters>, RSAParameters>(ref acidSigningKeys.Value, 1) = CreateRsaParameters(ref AcidSigningKeys[1]);
			}
			return _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<RSAParameters>, RSAParameters>(ref acidSigningKeys.Value, 2);
		}
	}

	public ref RSAParameters Package2SigningKeyParams
	{
		get
		{
			//IL_0017: Unknown result type (might be due to invalid IL or missing references)
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			ref Optional<RSAParameters> package2SigningKey = ref RsaSigningKeyParams.Package2SigningKey;
			if (!package2SigningKey.HasValue)
			{
				package2SigningKey.Set(default(RSAParameters));
				package2SigningKey.Value = CreateRsaParameters(ref Package2SigningKey);
			}
			return ref package2SigningKey.Value;
		}
	}

	public ref RSAParameters BetaNca0KeyAreaKeyParams
	{
		get
		{
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			ref Optional<RSAParameters> betaNca0KeyAreaKey = ref _rsaKeyParams.BetaNca0KeyAreaKey;
			if (!betaNca0KeyAreaKey.HasValue)
			{
				betaNca0KeyAreaKey.Set(CreateRsaParameters(ref BetaNca0KeyAreaKey));
			}
			return ref betaNca0KeyAreaKey.Value;
		}
	}

	public ref RSAParameters ETicketRsaKeyParams
	{
		get
		{
			//IL_0067: Unknown result type (might be due to invalid IL or missing references)
			//IL_006c: Unknown result type (might be due to invalid IL or missing references)
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			ref Optional<RSAParameters> eTicketRsaKey = ref _rsaKeyParams.ETicketRsaKey;
			if (!eTicketRsaKey.HasValue && !_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<byte>, byte>(ref ETicketRsaKey.PublicExponent, 4).IsZeros())
			{
				RSAParameters value = Rsa.RecoverParameters(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array256<byte>, byte>(in ETicketRsaKey.Modulus, 256), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<byte>, byte>(in ETicketRsaKey.PublicExponent, 4), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array256<byte>, byte>(in ETicketRsaKey.PrivateExponent, 256));
				eTicketRsaKey.Set(value);
			}
			return ref eTicketRsaKey.Value;
		}
	}

	public void SetSdSeed(global::System.ReadOnlySpan<byte> sdSeed)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		if (sdSeed.Length != 16)
		{
			throw new ArgumentException("Sd card encryption seed must be 16 bytes long.");
		}
		sdSeed.CopyTo((global::System.Span<byte>)SdCardEncryptionSeed);
		DeriveSdCardKeys();
	}

	public void SetMode(Mode mode)
	{
		_mode = mode;
	}

	/// <summary>
	/// Returns a new <see cref="T:LibHac.Common.Keys.KeySet" /> containing any keys that have been compiled into the library.
	/// </summary>
	/// <returns>The created <see cref="T:LibHac.Common.Keys.KeySet" /></returns>
	public static KeySet CreateDefaultKeySet()
	{
		return DefaultKeySet.CreateDefaultKeySet();
	}

	public static List<KeyInfo> CreateKeyInfoList()
	{
		return DefaultKeySet.CreateKeyList();
	}

	public void DeriveKeys(IProgressReport logger = null)
	{
		Mode currentMode = CurrentMode;
		SetMode(Mode.Prod);
		KeyDerivation.DeriveAllKeys(this, logger);
		SetMode(Mode.Dev);
		KeyDerivation.DeriveAllKeys(this, logger);
		SetMode(currentMode);
	}

	public void DeriveSdCardKeys()
	{
		KeyDerivation.DeriveSdCardKeys(this);
	}

	private static RSAParameters CreateRsaParameters([In][RequiresLocation] ref RsaKey key)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		RSAParameters result = default(RSAParameters);
		result.Exponent = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<byte>, byte>(in key.PublicExponent, 4).ToArray();
		result.Modulus = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array256<byte>, byte>(in key.Modulus, 256).ToArray();
		return result;
	}

	private static RSAParameters CreateRsaParameters([In][RequiresLocation] ref RsaFullKey key)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		RSAParameters result = default(RSAParameters);
		result.D = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array256<byte>, byte>(in key.PrivateExponent, 256).ToArray();
		result.DP = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array128<byte>, byte>(in key.Dp, 128).ToArray();
		result.DQ = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array128<byte>, byte>(in key.Dq, 128).ToArray();
		result.Exponent = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<byte>, byte>(in key.PublicExponent, 4).ToArray();
		result.InverseQ = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array128<byte>, byte>(in key.InverseQ, 128).ToArray();
		result.Modulus = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array256<byte>, byte>(in key.Modulus, 256).ToArray();
		result.P = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array128<byte>, byte>(in key.P, 128).ToArray();
		result.Q = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array128<byte>, byte>(in key.Q, 128).ToArray();
		return result;
	}
}
