namespace TotpAuthSharp.Models;

/// <summary>
///     The outcome of checking a code.
/// </summary>
public enum TotpStatus
{
    /// <summary>The code is wrong, has expired, or is not six digits.</summary>
    Invalid = 0,

    /// <summary>The code is right and has not been used before.</summary>
    Valid = 1,

    /// <summary>The code is right, but it or a later code has already been used. Reject it.</summary>
    AlreadyUsed = 2
}
