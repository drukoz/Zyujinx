using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Gc.Writer;

namespace LibHac.Gc;

public interface IGcApi
{
	IGcWriterApi Writer { get; }

	void InsertGameCard([In][RequiresLocation] ref SharedRef<IStorage> storage);

	void RemoveGameCard();

	void PresetInternalKeys(global::System.ReadOnlySpan<byte> gameCardKey, global::System.ReadOnlySpan<byte> gameCardCertificate);

	void Initialize(global::System.Memory<byte> workBuffer, ulong deviceBufferAddress);

	void FinalizeGc();

	void PowerOffGameCard();

	void RegisterDeviceVirtualAddress(global::System.Memory<byte> buffer, ulong deviceBufferAddress);

	void UnregisterDeviceVirtualAddress(global::System.Memory<byte> buffer, ulong deviceBufferAddress);

	Result GetInitializationResult();

	Result Activate();

	void Deactivate();

	Result SetCardToSecureMode();

	Result Read(global::System.Span<byte> destination, uint pageAddress, uint pageCount);

	void PutToSleep();

	void Awaken();

	bool IsCardInserted();

	bool IsCardActivationValid();

	Result GetCardStatus(out GameCardStatus outStatus);

	Result GetCardDeviceId(global::System.Span<byte> destBuffer);

	Result GetCardDeviceCertificate(global::System.Span<byte> destBuffer);

	Result ChallengeCardExistence(global::System.Span<byte> responseBuffer, global::System.ReadOnlySpan<byte> challengeSeedBuffer, global::System.ReadOnlySpan<byte> challengeValueBuffer);

	Result GetCardImageHash(global::System.Span<byte> destBuffer);

	Result GetGameCardIdSet(out GameCardIdSet outGcIdSet);

	void RegisterDetectionEventCallback(Action<object> function, object args);

	void UnregisterDetectionEventCallback();

	Result GetCardHeader(global::System.Span<byte> destBuffer);

	Result GetErrorInfo(out GameCardErrorReportInfo outErrorReportInfo);

	Result GetAsicCertificate(out GameCardAsicCertificateSet outCertificateSet);
}
