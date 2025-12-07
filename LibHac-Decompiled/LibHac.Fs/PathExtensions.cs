using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Fs;

/// <summary>
/// Contains functions like those in <see cref="T:System.Runtime.CompilerServices.Unsafe" /> because ref struct
/// types can't be used as generics yet.
/// </summary>
public static class PathExtensions
{
	/// <summary>
	/// Reinterprets the given read-only reference as a reference.
	/// </summary>
	/// <remarks><para>This function allows using a <see langword="using" /> expression with <see cref="T:LibHac.Fs.Path" />s
	/// while still being able to pass it by reference.</para>
	/// <para>This function is a static method instead of an instance method because
	/// as a static method we get escape analysis so the lifetime of the returned reference is restricted to that
	/// of the input <see langword="readonly" /> reference.</para></remarks>
	/// <param name="path">The read-only reference to reinterpret.</param>
	/// <returns>A reference to the given <see cref="T:LibHac.Fs.Path" />.</returns>
	public unsafe static ref Path Ref([In][ScopedRef][RequiresLocation] this ref Path path)
	{
		fixed (Path* ptr = &path)
		{
			return ref *ptr;
		}
	}

	public unsafe static ref Path GetNullRef()
	{
		Path* ptr = null;
		return ref *ptr;
	}

	public unsafe static bool IsNullRef([In][RequiresLocation] ref Path path)
	{
		fixed (Path* ptr = &path)
		{
			return ptr == null;
		}
	}
}
