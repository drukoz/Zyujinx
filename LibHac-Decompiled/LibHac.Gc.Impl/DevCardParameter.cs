using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct DevCardParameter
{
	public CardId1 CardId1;

	public CardId2 CardId2;

	public CardId3 CardId3;

	public uint RomAreaStartAddr;

	public uint BackupAreaStartAddr;

	public Array3<byte> ReservedAreaStartAddr;

	public DevCardRomSize RomSize;

	public Array2<byte> WaitCycle1ForRead;

	public Array2<byte> WaitCycle2ForRead;

	public byte SpeedChangeEmulateWaitCycle1FrequencyForRead;

	public Array3<byte> SpeedChangeEmulateWaitCycle1ForRead;

	public byte SpeedChangeEmulateWaitCycle2FrequencyForRead;

	public Array3<byte> SpeedChangeEmulateWaitCycle2ForRead;

	public Array3<byte> FirstReadPageWaitCycleForRead;

	public Array2<byte> WaitCycle1ForWrite;

	public Array3<byte> WaitCycle2ForWrite;

	public byte SpeedChangeEmulateWaitCycle1FrequencyForWrite;

	public Array3<byte> SpeedChangeEmulateWaitCycle1ForWrite;

	public byte SpeedChangeEmulateWaitCycle2FrequencyForWrite;

	public Array3<byte> SpeedChangeEmulateWaitCycle2ForWrite;

	public Array2<byte> WaitCycle1ForSetAccessPattern;

	public Array3<byte> WaitCycle2ForSetAccessPattern;

	public Array3<byte> WaitCycleForRefresh;

	public Array3<byte> WaitCycleForSetKey;

	public Array3<byte> WaitCycleForIRdInit;

	public Array3<byte> WaitCycleForISetInit1;

	public Array3<byte> WaitCycleForISetGen;

	public Array3<byte> WaitCycleForISetInit2;

	public DevCardNandSize NandSize;

	public Array436<byte> Reserved;
}
