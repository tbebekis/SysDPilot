namespace SysDPilot;

/// <summary>
/// Reads the services available in the system or current user scope.
/// </summary>
public interface IServiceManager
{
    /// <summary>
    /// Gets services in the selected scope.
    /// </summary>
    Task<IReadOnlyList<ServiceInfo>> ListServicesAsync(bool UserScope, CancellationToken CancellationToken);
    /// <summary>
    /// Applies an action to a service in the selected scope.
    /// </summary>
    Task<string> ExecuteAsync(ServiceAction Action, string Name, bool UserScope, CancellationToken CancellationToken);
    /// <summary>
    /// Reads recent journal entries for a service in the selected scope.
    /// </summary>
    Task<string> ReadRecentLogAsync(string Name, bool UserScope, CancellationToken CancellationToken);
}
