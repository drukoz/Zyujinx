using System;
using System.Runtime.CompilerServices;

namespace LibHac.Common;

public class HorizonResultException : LibHacException
{
	/// <summary>
	/// The result code of the error.
	/// </summary>
	[field: CompilerGenerated]
	public Result ResultValue
	{
		[CompilerGenerated]
		get;
	}

	/// <summary>
	/// The original, internal result code if it was converted to a more general external result code.
	/// </summary>
	[field: CompilerGenerated]
	public Result InternalResultValue
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public string InnerMessage
	{
		[CompilerGenerated]
		get;
	}

	public override string Message
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(InnerMessage))
			{
				return ResultValue.ToStringWithName() + ": " + InnerMessage;
			}
			return ResultValue.ToStringWithName();
		}
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:LibHac.Common.HorizonResultException" /> class. 
	/// </summary>
	/// <param name="result">The result code for the reason for the exception.</param>
	public HorizonResultException(Result result)
	{
		InternalResultValue = result;
		ResultValue = result;
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:LibHac.Common.HorizonResultException" /> class with a specified error message.
	/// </summary>
	/// <param name="result">The result code for the reason for the exception.</param>
	/// <param name="message">The error message that explains the reason for the exception.</param>
	public HorizonResultException(Result result, string message)
	{
		InternalResultValue = result;
		ResultValue = result;
		InnerMessage = message;
	}

	/// <summary>
	///  Initializes a new instance of the <see cref="T:LibHac.Common.HorizonResultException" /> class with a specified error message
	///  and a reference to the inner exception that is the cause of this exception.
	/// </summary>
	/// <param name="result">The result code for the reason for the exception.</param>
	/// <param name="message">The error message that explains the reason for the exception.</param>
	/// <param name="innerException">The exception that is the cause of the current exception, or a null reference if no inner exception is specified.</param>
	public HorizonResultException(Result result, string message, global::System.Exception innerException)
		: base(string.Empty, innerException)
	{
		InternalResultValue = result;
		ResultValue = result;
		InnerMessage = message;
	}

	/// <summary>
	///     Gets if this <see cref="T:LibHac.Common.HorizonResultException" /> is of the specified <see cref="T:LibHac.Result.Base" />.
	/// </summary>
	public bool IsOfResultType(Result.Base resultType)
	{
		if (!(ResultValue == resultType.Value))
		{
			return InternalResultValue == resultType.Value;
		}
		return true;
	}

	/// <summary>
	///     Gets if this <see cref="T:LibHac.Common.HorizonResultException" />'s internal result matches the string error code.
	/// </summary>
	public bool IsOfResultCode(string errorCode)
	{
		if (!ResultValue.ErrorCode.Equals(errorCode))
		{
			return InternalResultValue.ErrorCode.Equals(errorCode);
		}
		return true;
	}
}
