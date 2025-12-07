using System;
using System.Diagnostics.CodeAnalysis;
using LibHac.Common;
using LibHac.Common.FixedArrays;

namespace LibHac.Ns;

public struct ApplicationControlProperty
{
	public struct ApplicationTitle
	{
		public Array512<byte> Name;

		public Array256<byte> Publisher;

		[UnscopedRef]
		public readonly U8Span NameString => new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array512<byte>, byte>(in Name, 512));

		[UnscopedRef]
		public readonly U8Span PublisherString => new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array256<byte>, byte>(in Publisher, 256));
	}

	public struct ApplicationNeighborDetectionClientConfiguration
	{
		public ApplicationNeighborDetectionGroupConfiguration SendGroupConfiguration;

		public Array16<ApplicationNeighborDetectionGroupConfiguration> ReceivableGroupConfigurations;
	}

	public struct ApplicationNeighborDetectionGroupConfiguration
	{
		public ulong GroupId;

		public Array16<byte> Key;
	}

	public struct ApplicationJitConfiguration
	{
		public JitConfigurationFlag Flags;

		public long MemorySize;
	}

	public struct RequiredAddOnContentsSetBinaryDescriptor
	{
		public Array32<ushort> Descriptors;
	}

	public struct AccessibleLaunchRequiredVersionValue
	{
		public Array8<ulong> ApplicationId;
	}

	public enum Language
	{
		AmericanEnglish,
		BritishEnglish,
		Japanese,
		French,
		German,
		LatinAmericanSpanish,
		Spanish,
		Italian,
		Dutch,
		CanadianFrench,
		Portuguese,
		Russian,
		Korean,
		TraditionalChinese,
		SimplifiedChinese,
		BrazilianPortuguese
	}

	public enum Organization
	{
		CERO,
		GRACGCRB,
		GSRMR,
		ESRB,
		ClassInd,
		USK,
		PEGI,
		PEGIPortugal,
		PEGIBBFC,
		Russian,
		ACB,
		OFLC,
		IARCGeneric
	}

	public enum StartupUserAccountValue : byte
	{
		None,
		Required,
		RequiredWithNetworkServiceAccountAvailable
	}

	public enum UserAccountSwitchLockValue : byte
	{
		Disable,
		Enable
	}

	public enum AddOnContentRegistrationTypeValue : byte
	{
		AllOnLaunch,
		OnDemand
	}

	[Flags]
	public enum AttributeFlagValue
	{
		None = 0,
		Demo = 1,
		RetailInteractiveDisplay = 2
	}

	public enum ParentalControlFlagValue
	{
		None,
		FreeCommunication
	}

	public enum ScreenshotValue : byte
	{
		Allow,
		Deny
	}

	public enum VideoCaptureValue : byte
	{
		Disable,
		Manual,
		Enable
	}

	public enum DataLossConfirmationValue : byte
	{
		None,
		Required
	}

	public enum PlayLogPolicyValue : byte
	{
		Open = 0,
		LogOnly = 1,
		None = 2,
		Closed = 3,
		All = 0
	}

	public enum LogoTypeValue : byte
	{
		LicensedByNintendo,
		DistributedByNintendo,
		Nintendo
	}

	public enum LogoHandlingValue : byte
	{
		Auto,
		Manual
	}

	public enum RuntimeAddOnContentInstallValue : byte
	{
		Deny,
		AllowAppend,
		AllowAppendButDontDownloadWhenUsingNetwork
	}

	public enum RuntimeParameterDeliveryValue : byte
	{
		Always,
		AlwaysIfUserStateMatched,
		OnRestart
	}

	public enum CrashReportValue : byte
	{
		Deny,
		Allow
	}

	public enum HdcpValue : byte
	{
		None,
		Required
	}

	[Flags]
	public enum StartupUserAccountOptionFlagValue : byte
	{
		None = 0,
		IsOptional = 1
	}

	public enum PlayLogQueryCapabilityValue : byte
	{
		None,
		WhiteList,
		All
	}

	[Flags]
	public enum RepairFlagValue : byte
	{
		None = 0,
		SuppressGameCardAccess = 1
	}

	[Flags]
	public enum RequiredNetworkServiceLicenseOnLaunchValue : byte
	{
		None = 0,
		Common = 1
	}

	[Flags]
	public enum JitConfigurationFlag : ulong
	{
		None = 0uL,
		Enabled = 1uL
	}

	[Flags]
	public enum PlayReportPermissionValue : byte
	{
		None = 0,
		TargetMarketing = 1
	}

	public enum CrashScreenshotForProdValue : byte
	{
		Deny,
		Allow
	}

	public enum CrashScreenshotForDevValue : byte
	{
		Deny,
		Allow
	}

	public Array16<ApplicationTitle> Title;

	public Array37<byte> Isbn;

	public StartupUserAccountValue StartupUserAccount;

	public UserAccountSwitchLockValue UserAccountSwitchLock;

	public AddOnContentRegistrationTypeValue AddOnContentRegistrationType;

	public AttributeFlagValue AttributeFlag;

	public uint SupportedLanguageFlag;

	public ParentalControlFlagValue ParentalControlFlag;

	public ScreenshotValue Screenshot;

	public VideoCaptureValue VideoCapture;

	public DataLossConfirmationValue DataLossConfirmation;

	public PlayLogPolicyValue PlayLogPolicy;

	public ulong PresenceGroupId;

	public Array32<sbyte> RatingAge;

	public Array16<byte> DisplayVersion;

	public ulong AddOnContentBaseId;

	public ulong SaveDataOwnerId;

	public long UserAccountSaveDataSize;

	public long UserAccountSaveDataJournalSize;

	public long DeviceSaveDataSize;

	public long DeviceSaveDataJournalSize;

	public long BcatDeliveryCacheStorageSize;

	public Array8<byte> ApplicationErrorCodeCategory;

	public Array8<ulong> LocalCommunicationId;

	public LogoTypeValue LogoType;

	public LogoHandlingValue LogoHandling;

	public RuntimeAddOnContentInstallValue RuntimeAddOnContentInstall;

	public RuntimeParameterDeliveryValue RuntimeParameterDelivery;

	public Array2<byte> Reserved30F4;

	public CrashReportValue CrashReport;

	public HdcpValue Hdcp;

	public ulong SeedForPseudoDeviceId;

	public Array65<byte> BcatPassphrase;

	public StartupUserAccountOptionFlagValue StartupUserAccountOption;

	public Array6<byte> ReservedForUserAccountSaveDataOperation;

	public long UserAccountSaveDataSizeMax;

	public long UserAccountSaveDataJournalSizeMax;

	public long DeviceSaveDataSizeMax;

	public long DeviceSaveDataJournalSizeMax;

	public long TemporaryStorageSize;

	public long CacheStorageSize;

	public long CacheStorageJournalSize;

	public long CacheStorageDataAndJournalSizeMax;

	public ushort CacheStorageIndexMax;

	public byte Reserved318A;

	public byte RuntimeUpgrade;

	public uint SupportingLimitedLicenses;

	public Array16<ulong> PlayLogQueryableApplicationId;

	public PlayLogQueryCapabilityValue PlayLogQueryCapability;

	public RepairFlagValue RepairFlag;

	public byte ProgramIndex;

	public RequiredNetworkServiceLicenseOnLaunchValue RequiredNetworkServiceLicenseOnLaunchFlag;

	public Array4<byte> Reserved3214;

	public ApplicationNeighborDetectionClientConfiguration NeighborDetectionClientConfiguration;

	public ApplicationJitConfiguration JitConfiguration;

	public RequiredAddOnContentsSetBinaryDescriptor RequiredAddOnContentsSetBinaryDescriptors;

	public PlayReportPermissionValue PlayReportPermission;

	public CrashScreenshotForProdValue CrashScreenshotForProd;

	public CrashScreenshotForDevValue CrashScreenshotForDev;

	public byte ContentsAvailabilityTransitionPolicy;

	public Array4<byte> Reserved3404;

	public AccessibleLaunchRequiredVersionValue AccessibleLaunchRequiredVersion;

	public Array3000<byte> Reserved3448;

	public static readonly string[] LanguageCodes = new string[16]
	{
		"en-US", "en-GB", "ja", "fr", "de", "es-419", "es", "it", "nl", "fr-CA",
		"pt", "ru", "ko", "zh-Hans", "zh-Hant", "pt-BR"
	};

	[UnscopedRef]
	public readonly U8Span IsbnString => new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array37<byte>, byte>(in Isbn, 37));

	[UnscopedRef]
	public readonly U8Span DisplayVersionString => new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in DisplayVersion, 16));

	[UnscopedRef]
	public readonly U8Span ApplicationErrorCodeCategoryString => new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array8<byte>, byte>(in ApplicationErrorCodeCategory, 8));

	[UnscopedRef]
	public readonly U8Span BcatPassphraseString => new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array65<byte>, byte>(in BcatPassphrase, 65));
}
