namespace TotpAuthSharp.Models;

/// <summary>
///     The result of checking a code with replay protection. The default value is <see cref="TotpStatus.Invalid" />.
/// </summary>
public readonly struct TotpResult
{
    private readonly long _timeStep;

    /// <summary>
    ///     Creates a result, for your own validator or a mock in tests.
    /// </summary>
    /// <param name="status">The outcome.</param>
    /// <param name="timeStep">The time step the code belongs to. Ignored when the code is invalid.</param>
    public TotpResult(TotpStatus status, long timeStep = -1)
    {
        Status = status;
        _timeStep = timeStep;
    }

    /// <summary>The outcome. Accept the code only when this is <see cref="TotpStatus.Valid" />.</summary>
    public TotpStatus Status { get; }

    /// <summary>True only when the code is right and has not been used before.</summary>
    public bool IsValid => Status == TotpStatus.Valid;

    /// <summary>
    ///     The time step the code belongs to, or -1 when it is invalid. After a successful sign-in, store it as the
    ///     user's last used time step.
    /// </summary>
    public long TimeStep => Status == TotpStatus.Invalid ? -1 : _timeStep;
}
