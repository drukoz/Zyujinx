using System;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

/// <summary>
/// Iterates through the <see cref="T:LibHac.Fs.SaveDataInfo" /> of the save data
/// in a single save data space.
/// </summary>
public interface ISaveDataInfoReader : global::System.IDisposable
{
	/// <summary>
	/// Returns the next <see cref="T:LibHac.Fs.SaveDataInfo" /> entries. This method will continue writing
	/// entries to <paramref name="saveDataInfoBuffer" /> until there is either no more space
	/// in the buffer, or until there are no more entries to iterate.
	/// </summary>
	/// <param name="readCount">If the method returns successfully, contains the number
	/// of <see cref="T:LibHac.Fs.SaveDataInfo" /> written to <paramref name="saveDataInfoBuffer" />.
	/// A value of 0 indicates that there are no more entries to iterate, or the buffer is too small.</param>
	/// <param name="saveDataInfoBuffer">The buffer in which to write the <see cref="T:LibHac.Fs.SaveDataInfo" />.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	Result Read(out long readCount, OutBuffer saveDataInfoBuffer);
}
