namespace SysDPilot;

/// <summary>
/// Describes a service and its current runtime and installation states.
/// </summary>
public sealed record ServiceInfo(string Name, string Description, string RuntimeState, string EnablementState)
{
    /// <summary>Gets whether the service is active.</summary>
    public bool IsActive => RuntimeState == "active";
    /// <summary>Gets whether the service is inactive or has failed.</summary>
    public bool IsInactiveOrFailed => RuntimeState is "inactive" or "failed";
}
