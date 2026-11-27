namespace SysDPilot;

public partial class MainWindow : Window
{
    // ● private fields
    GridLength fLogHeight;
    MenuFlyout fThemeMenu;
    readonly IServiceManager fServiceManager = new SystemdServiceManager();
    readonly DispatcherTimer fServiceRefreshTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    CancellationTokenSource fServiceLoad;
    CancellationTokenSource fServiceAction;
    IReadOnlyList<ServiceInfo> fServices = Array.Empty<ServiceInfo>();

    // ● private methods
    void WindowInitialize()
    {
        btnRefreshServices.Click += AnyClick;
        btnAbout.Click += AnyClick;
        btnToggleLog.Click += AnyClick;
        btnClearLog.Click += AnyClick;
        btnStartService.Click += AnyClick;
        btnStopService.Click += AnyClick;
        btnRestartService.Click += AnyClick;
        btnEnableService.Click += AnyClick;
        btnDisableService.Click += AnyClick;
        lboServices.SelectionChanged += ServiceSelectionChanged;
        btnTheme.Click += AnyClick;
        fThemeMenu = (MenuFlyout)Resources["ThemeMenu"];
        foreach (MenuItem Item in fThemeMenu.Items)
            Item.Click += AnyClick;

        UpdateServiceActions();
        cboServiceScope.SelectionChanged += ServiceScopeSelectionChanged;
        edtServiceSearch.TextChanged += ServiceSearchTextChanged;
        Opened += WindowOpened;
        Closed += WindowClosed;
        fServiceRefreshTimer.Tick += ServiceRefreshTick;
        edtLog.Text = "Application started.";
    }
    async Task LoadServicesAsync(string SelectedName = null, bool BackgroundRefresh = false)
    {
        fServiceLoad?.Cancel();
        using (var Load = new CancellationTokenSource())
        {
            fServiceLoad = Load;
            bool UserScope = cboServiceScope.SelectedIndex == 1;
            string Scope = UserScope ? "User" : "System";
            if (!BackgroundRefresh)
            {
                fServices = Array.Empty<ServiceInfo>();
                lboServices.ItemsSource = null;
                lblStatus.Text = $"Loading {Scope} services…";
            }
            try
            {
                IReadOnlyList<ServiceInfo> Services = await fServiceManager.ListServicesAsync(UserScope, Load.Token);
                if (!Load.IsCancellationRequested)
                {
                    if (!BackgroundRefresh || !fServices.SequenceEqual(Services))
                    {
                        SelectedName ??= (lboServices.SelectedItem as ServiceInfo)?.Name;
                        fServices = Services;
                        FilterServices();
                        if (SelectedName != null)
                            lboServices.SelectedItem = lboServices.Items.OfType<ServiceInfo>()
                                .FirstOrDefault(Service => Service.Name == SelectedName);
                    }
                    lblStatus.Text = $"{Scope} services: {Services.Count}";
                    if (!BackgroundRefresh)
                        AppendActivity($"Loaded {Services.Count} {Scope} services.");
                }
            }
            catch (OperationCanceledException) when (Load.IsCancellationRequested)
            {
            }
            catch (Exception Error) when (Error is Win32Exception or InvalidOperationException or TimeoutException)
            {
                if (!Load.IsCancellationRequested)
                {
                    string Status = BackgroundRefresh && fServices.Count > 0
                        ? $"Could not refresh {Scope} services (showing last known state)"
                        : $"Could not load {Scope} services";
                    if (!BackgroundRefresh || lblStatus.Text != Status)
                        AppendActivity($"{Status}: {Error.Message}");
                    lblStatus.Text = Status;
                }
            }
            finally
            {
                if (fServiceLoad == Load)
                    fServiceLoad = null;
            }
        }
    }
    void UpdateServiceActions()
    {
        btnRefreshServices.IsEnabled = fServiceAction == null;
        ServiceInfo Service = lboServices.SelectedItem as ServiceInfo;
        bool HasSelection = Service != null && fServiceAction == null;
        bool IsTemplate = Service?.Name.EndsWith("@.service", StringComparison.Ordinal) == true;
        bool IsMasked = Service?.EnablementState is "masked" or "masked-runtime";
        btnStartService.IsEnabled = HasSelection && !IsTemplate && !IsMasked && Service.RuntimeState != "active";
        btnStopService.IsEnabled = HasSelection && !IsTemplate && Service.RuntimeState is "active" or "activating" or "reloading";
        btnRestartService.IsEnabled = HasSelection && !IsTemplate && !IsMasked && Service.RuntimeState == "active";
        btnEnableService.IsEnabled = HasSelection && !IsTemplate && Service.EnablementState == "disabled";
        btnDisableService.IsEnabled = HasSelection && !IsTemplate && Service.EnablementState == "enabled";
    }
    async Task ExecuteServiceActionAsync(ServiceAction Action, ServiceInfo Service)
    {
        using (var Operation = new CancellationTokenSource())
        {
            fServiceLoad?.Cancel();
            fServiceAction = Operation;
            cboServiceScope.IsEnabled = false;
            UpdateServiceActions();
            bool UserScope = cboServiceScope.SelectedIndex == 1;
            string Target = $"{Service.Name} ({(UserScope ? "User" : "System")})";
            try
            {
                if (Action is ServiceAction.Stop or ServiceAction.Restart &&
                    !await MessageBox.YesNo($"{Action} {Target}?", this))
                    return;

                lblStatus.Text = $"{Action} {Target}…";
                AppendActivity(lblStatus.Text);
                try
                {
                    string Output = await fServiceManager.ExecuteAsync(Action, Service.Name, UserScope, Operation.Token);
                    AppendActivity($"{Action} completed for {Target}.");
                    if (!string.IsNullOrWhiteSpace(Output))
                        AppendActivity(Output);
                }
                catch (OperationCanceledException) when (Operation.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception Error) when (Error is Win32Exception or InvalidOperationException or ArgumentException)
                {
                    AppendActivity($"{Action} failed for {Target}: {Error.Message}");
                    if (!Operation.IsCancellationRequested)
                        await MessageBox.ServiceError($"{Action} failed for {Target}.{Environment.NewLine}{Error.Message}",
                            Token => fServiceManager.ReadRecentLogAsync(Service.Name, UserScope, Token), this);
                }

                if (!Operation.IsCancellationRequested)
                    await LoadServicesAsync(Service.Name);
            }
            finally
            {
                fServiceAction = null;
                cboServiceScope.IsEnabled = true;
                UpdateServiceActions();
            }
        }
    }
    void FilterServices()
    {
        string Search = edtServiceSearch.Text?.Trim();
        if (string.IsNullOrEmpty(Search))
        {
            lboServices.ItemsSource = fServices;
            return;
        }

        var Matches = new List<ServiceInfo>();
        foreach (ServiceInfo Service in fServices)
        {
            if (Service.Name.Contains(Search, StringComparison.OrdinalIgnoreCase) ||
                Service.Description.Contains(Search, StringComparison.OrdinalIgnoreCase))
                Matches.Add(Service);
        }

        lboServices.ItemsSource = Matches;
    }
    void SetLogVisible(bool IsVisible)
    {
        RowDefinition LogRow = pnlContent.RowDefinitions[2];
        if (IsVisible)
            LogRow.Height = fLogHeight;
        else
        {
            fLogHeight = LogRow.Height;
            LogRow.Height = new GridLength(0);
        }

        pnlLog.IsVisible = IsVisible;
        LogSplitter.IsVisible = IsVisible;
    }

    // ● event handlers
    async void WindowOpened(object Sender, EventArgs Args)
    {
        fServiceRefreshTimer.Start();
        await LoadServicesAsync();
    }
    void WindowClosed(object Sender, EventArgs Args)
    {
        fServiceRefreshTimer.Stop();
        fServiceLoad?.Cancel();
        fServiceAction?.Cancel();
    }
    async void ServiceRefreshTick(object Sender, EventArgs Args)
    {
        if (fServiceLoad == null && fServiceAction == null)
            await LoadServicesAsync(BackgroundRefresh: true);
    }
    async void ServiceScopeSelectionChanged(object Sender, SelectionChangedEventArgs Args) => await LoadServicesAsync();
    void ServiceSearchTextChanged(object Sender, TextChangedEventArgs Args) => FilterServices();
    void ServiceSelectionChanged(object Sender, SelectionChangedEventArgs Args) => UpdateServiceActions();
    async void AnyClick(object Sender, RoutedEventArgs Args)
    {
        if (Sender == btnRefreshServices && fServiceAction == null)
        {
            lblStatus.Text = "Refreshing services…";
            await LoadServicesAsync(BackgroundRefresh: true);
        }
        else if (Sender == btnAbout)
            await AboutDialog.ShowModal(this);
        else if (Sender == btnTheme)
        {
            foreach (MenuItem Item in fThemeMenu.Items)
                Item.IsChecked = Equals(Item.Tag, Application.Current.RequestedThemeVariant);

            fThemeMenu.ShowAt(btnTheme);
        }
        else if (Sender is MenuItem { Tag: ThemeVariant Variant })
            Application.Current.RequestedThemeVariant = Variant;
        else if (Sender == btnToggleLog)
            SetLogVisible(!pnlLog.IsVisible);
        else if (Sender == btnClearLog)
        {
            edtLog.Clear();
            lblStatus.Text = "Activity log cleared";
        }
        else if (Sender is Button { Tag: ServiceAction Action } && fServiceAction == null &&
                 lboServices.SelectedItem is ServiceInfo Service)
        {
            await ExecuteServiceActionAsync(Action, Service);
        }
    }

    // ● constructor
    public MainWindow()
    {
        InitializeComponent();
        WindowInitialize();
    }

    // ● internal methods
    /// <summary>
    /// Appends an activity entry on the UI thread.
    /// </summary>
    internal void AppendActivity(string Message)
    {
        edtLog.Text = string.IsNullOrEmpty(edtLog.Text) ? Message : edtLog.Text + Environment.NewLine + Message;
    }
}
