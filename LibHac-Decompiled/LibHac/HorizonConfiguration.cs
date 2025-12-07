using System.Runtime.CompilerServices;
using LibHac.Os;

namespace LibHac;

/// <summary>
/// Contains configuration options for instantiating a <see cref="T:LibHac.Horizon" /> object.
/// </summary>
public class HorizonConfiguration
{
	/// <summary>
	/// Used when getting the current system <see cref="T:LibHac.Os.Tick" />.
	/// If <see langword="null" />, a default <see cref="T:LibHac.Os.ITickGenerator" /> is used.
	/// </summary>
	[field: CompilerGenerated]
	public ITickGenerator? TickGenerator
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
