namespace SysDPilot;

/// <summary>
/// Reads service information from the local systemd manager using systemctl.
/// </summary>
public sealed class SystemdServiceManager : IServiceManager
{
    // ● private methods
    static Task<string> RunAsync(string Command, bool UserScope, CancellationToken CancellationToken, string Name = null)
    {
        var StartInfo = new ProcessStartInfo("systemctl");
        StartInfo.ArgumentList.Add(UserScope ? "--user" : "--system");
        StartInfo.ArgumentList.Add("--no-pager");
        StartInfo.ArgumentList.Add("--no-legend");
        StartInfo.ArgumentList.Add("--plain");
        StartInfo.ArgumentList.Add("--full");
        StartInfo.ArgumentList.Add("--type=service");
        if (Command == "list-units")
            StartInfo.ArgumentList.Add("--all");
        StartInfo.ArgumentList.Add(Command);
        if (Name != null)
        {
            StartInfo.ArgumentList.Add("--");
            StartInfo.ArgumentList.Add(Name);
        }

        return RunProcessAsync(StartInfo, Name != null, CancellationToken);
    }
    static async Task<string> RunProcessAsync(ProcessStartInfo StartInfo, bool IncludeDiagnostics, CancellationToken CancellationToken)
    {
        CancellationToken.ThrowIfCancellationRequested();
        StartInfo.UseShellExecute = false;
        StartInfo.RedirectStandardOutput = true;
        StartInfo.RedirectStandardError = true;
        StartInfo.Environment["LC_ALL"] = "C";
        StartInfo.Environment["SYSTEMD_COLORS"] = "0";

        using (Process CommandProcess = Process.Start(StartInfo))
        {
            Task<string> Output = CommandProcess.StandardOutput.ReadToEndAsync(CancellationToken);
            Task<string> Error = CommandProcess.StandardError.ReadToEndAsync(CancellationToken);
            try
            {
                await CommandProcess.WaitForExitAsync(CancellationToken).ConfigureAwait(false);
                await Task.WhenAll(Output, Error).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    CommandProcess.Kill();
                }
                catch (InvalidOperationException)
                {
                    // The process exited before it could be stopped.
                }

                throw;
            }

            if (CommandProcess.ExitCode != 0)
                throw new InvalidOperationException($"{StartInfo.FileName}: {Error.Result.Trim()}");

            return IncludeDiagnostics ? (Output.Result + Environment.NewLine + Error.Result).Trim() : Output.Result;
        }
    }

    // ● public methods
    /// <inheritdoc />
    public async Task<IReadOnlyList<ServiceInfo>> ListServicesAsync(bool UserScope, CancellationToken CancellationToken)
    {
        using (var Timeout = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken))
        {
            Timeout.CancelAfter(TimeSpan.FromSeconds(15));
            try
            {
                string Units = await RunAsync("list-units", UserScope, Timeout.Token).ConfigureAwait(false);
                string Files = await RunAsync("list-unit-files", UserScope, Timeout.Token).ConfigureAwait(false);
                var Services = new SortedDictionary<string, ServiceInfo>(StringComparer.Ordinal);
                foreach (string Line in Files.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] Parts = Line.Split((char[])null, 3, StringSplitOptions.RemoveEmptyEntries);
                    if (Parts.Length >= 2 && Parts[0].EndsWith(".service", StringComparison.Ordinal))
                        Services[Parts[0]] = new ServiceInfo(Parts[0], string.Empty, "—", Parts[1]);
                }

                foreach (string Line in Units.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] Parts = Line.Split((char[])null, 5, StringSplitOptions.RemoveEmptyEntries);
                    if (Parts.Length < 4 || !Parts[0].EndsWith(".service", StringComparison.Ordinal))
                        continue;

                    Services.TryGetValue(Parts[0], out ServiceInfo Installed);
                    Services[Parts[0]] = new ServiceInfo(Parts[0], Parts.Length == 5 ? Parts[4].Trim() : string.Empty,
                        Parts[2], Installed?.EnablementState ?? "—");
                }

                return new List<ServiceInfo>(Services.Values);
            }
            catch (OperationCanceledException) when (!CancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException("systemctl did not respond within 15 seconds.");
            }
        }
    }
    /// <inheritdoc />
    public Task<string> ExecuteAsync(ServiceAction Action, string Name, bool UserScope, CancellationToken CancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        if (!Name.EndsWith(".service", StringComparison.Ordinal) || Name.IndexOfAny(['/', '*', '?', '[', ']']) >= 0)
            throw new ArgumentException("Expected a single service unit name.", nameof(Name));

        string Command = Action switch
        {
            ServiceAction.Start => "start",
            ServiceAction.Stop => "stop",
            ServiceAction.Restart => "restart",
            ServiceAction.Enable => "enable",
            ServiceAction.Disable => "disable",
            _ => throw new ArgumentOutOfRangeException(nameof(Action))
        };
        return RunAsync(Command, UserScope, CancellationToken, Name);
    }
    /// <inheritdoc />
    public async Task<string> ReadRecentLogAsync(string Name, bool UserScope, CancellationToken CancellationToken)
    {
        var StartInfo = new ProcessStartInfo("journalctl");
        StartInfo.ArgumentList.Add(UserScope ? "--user" : "--system");
        StartInfo.ArgumentList.Add("--boot");
        StartInfo.ArgumentList.Add("--no-pager");
        StartInfo.ArgumentList.Add("--lines=30");
        StartInfo.ArgumentList.Add($"--unit={Name}");

        using (var Timeout = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken))
        {
            Timeout.CancelAfter(TimeSpan.FromSeconds(5));
            try
            {
                return await RunProcessAsync(StartInfo, true, Timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!CancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException("journalctl did not respond within 5 seconds.");
            }
        }
    }
}
