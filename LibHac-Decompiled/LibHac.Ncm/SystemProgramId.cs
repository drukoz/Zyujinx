namespace LibHac.Ncm;

public readonly struct SystemProgramId
{
	public readonly ulong Value;

	public static SystemProgramId Start => new SystemProgramId(72057594037927936uL);

	public static SystemProgramId Fs => new SystemProgramId(72057594037927936uL);

	public static SystemProgramId Loader => new SystemProgramId(72057594037927937uL);

	public static SystemProgramId Ncm => new SystemProgramId(72057594037927938uL);

	public static SystemProgramId Pm => new SystemProgramId(72057594037927939uL);

	public static SystemProgramId Sm => new SystemProgramId(72057594037927940uL);

	public static SystemProgramId Boot => new SystemProgramId(72057594037927941uL);

	public static SystemProgramId Usb => new SystemProgramId(72057594037927942uL);

	public static SystemProgramId Tma => new SystemProgramId(72057594037927943uL);

	public static SystemProgramId Boot2 => new SystemProgramId(72057594037927944uL);

	public static SystemProgramId Settings => new SystemProgramId(72057594037927945uL);

	public static SystemProgramId Bus => new SystemProgramId(72057594037927946uL);

	public static SystemProgramId Bluetooth => new SystemProgramId(72057594037927947uL);

	public static SystemProgramId Bcat => new SystemProgramId(72057594037927948uL);

	public static SystemProgramId Dmnt => new SystemProgramId(72057594037927949uL);

	public static SystemProgramId Friends => new SystemProgramId(72057594037927950uL);

	public static SystemProgramId Nifm => new SystemProgramId(72057594037927951uL);

	public static SystemProgramId Ptm => new SystemProgramId(72057594037927952uL);

	public static SystemProgramId Shell => new SystemProgramId(72057594037927953uL);

	public static SystemProgramId BsdSockets => new SystemProgramId(72057594037927954uL);

	public static SystemProgramId Hid => new SystemProgramId(72057594037927955uL);

	public static SystemProgramId Audio => new SystemProgramId(72057594037927956uL);

	public static SystemProgramId LogManager => new SystemProgramId(72057594037927957uL);

	public static SystemProgramId Wlan => new SystemProgramId(72057594037927958uL);

	public static SystemProgramId Cs => new SystemProgramId(72057594037927959uL);

	public static SystemProgramId Ldn => new SystemProgramId(72057594037927960uL);

	public static SystemProgramId NvServices => new SystemProgramId(72057594037927961uL);

	public static SystemProgramId Pcv => new SystemProgramId(72057594037927962uL);

	public static SystemProgramId Ppc => new SystemProgramId(72057594037927963uL);

	public static SystemProgramId NvnFlinger => new SystemProgramId(72057594037927964uL);

	public static SystemProgramId Pcie => new SystemProgramId(72057594037927965uL);

	public static SystemProgramId Account => new SystemProgramId(72057594037927966uL);

	public static SystemProgramId Ns => new SystemProgramId(72057594037927967uL);

	public static SystemProgramId Nfc => new SystemProgramId(72057594037927968uL);

	public static SystemProgramId Psc => new SystemProgramId(72057594037927969uL);

	public static SystemProgramId CapSrv => new SystemProgramId(72057594037927970uL);

	public static SystemProgramId Am => new SystemProgramId(72057594037927971uL);

	public static SystemProgramId Ssl => new SystemProgramId(72057594037927972uL);

	public static SystemProgramId Nim => new SystemProgramId(72057594037927973uL);

	public static SystemProgramId Cec => new SystemProgramId(72057594037927974uL);

	public static SystemProgramId Tspm => new SystemProgramId(72057594037927975uL);

	public static SystemProgramId Spl => new SystemProgramId(72057594037927976uL);

	public static SystemProgramId Lbl => new SystemProgramId(72057594037927977uL);

	public static SystemProgramId Btm => new SystemProgramId(72057594037927978uL);

	public static SystemProgramId Erpt => new SystemProgramId(72057594037927979uL);

	public static SystemProgramId Time => new SystemProgramId(72057594037927980uL);

	public static SystemProgramId Vi => new SystemProgramId(72057594037927981uL);

	public static SystemProgramId Pctl => new SystemProgramId(72057594037927982uL);

	public static SystemProgramId Npns => new SystemProgramId(72057594037927983uL);

	public static SystemProgramId Eupld => new SystemProgramId(72057594037927984uL);

	public static SystemProgramId Arp => new SystemProgramId(72057594037927985uL);

	public static SystemProgramId Glue => new SystemProgramId(72057594037927985uL);

	public static SystemProgramId Eclct => new SystemProgramId(72057594037927986uL);

	public static SystemProgramId Es => new SystemProgramId(72057594037927987uL);

	public static SystemProgramId Fatal => new SystemProgramId(72057594037927988uL);

	public static SystemProgramId Grc => new SystemProgramId(72057594037927989uL);

	public static SystemProgramId Creport => new SystemProgramId(72057594037927990uL);

	public static SystemProgramId Ro => new SystemProgramId(72057594037927991uL);

	public static SystemProgramId Profiler => new SystemProgramId(72057594037927992uL);

	public static SystemProgramId Sdb => new SystemProgramId(72057594037927993uL);

	public static SystemProgramId Migration => new SystemProgramId(72057594037927994uL);

	public static SystemProgramId Jit => new SystemProgramId(72057594037927995uL);

	public static SystemProgramId JpegDec => new SystemProgramId(72057594037927996uL);

	public static SystemProgramId SafeMode => new SystemProgramId(72057594037927997uL);

	public static SystemProgramId Olsc => new SystemProgramId(72057594037927998uL);

	public static SystemProgramId Dt => new SystemProgramId(72057594037927999uL);

	public static SystemProgramId Nd => new SystemProgramId(72057594037928000uL);

	public static SystemProgramId Ngct => new SystemProgramId(72057594037928001uL);

	public static SystemProgramId Pgl => new SystemProgramId(72057594037928002uL);

	public static SystemProgramId End => new SystemProgramId(72057594037929983uL);

	public SystemProgramId(ulong value)
	{
		Value = value;
	}

	public static implicit operator ProgramId(SystemProgramId id)
	{
		return new ProgramId(id.Value);
	}

	public static bool IsSystemProgramId(ProgramId programId)
	{
		if (Start <= programId)
		{
			return programId <= End;
		}
		return false;
	}

	public static bool IsSystemProgramId(SystemProgramId id)
	{
		return true;
	}
}
