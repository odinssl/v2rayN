using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;

namespace ServiceLib.ViewModels;

public class ProfileGroupModel : ReactiveObject
{
    private bool _isExpanded;
    private bool _isActive;
    private string _statusText = string.Empty;

    public string GroupName { get; set; } = string.Empty;
    public ObservableCollection<ProfileItemModel> Items { get; } = [];
    public string CountText => Items.Count == 1 ? "1 config" : $"{Items.Count} configs";
    public string ActiveSummary { get; set; } = string.Empty;

    public string StatusText
    {
        get => _statusText;
        set
        {
            this.RaiseAndSetIfChanged(ref _statusText, value);
            this.RaisePropertyChanged(nameof(HasStatusText));
        }
    }

    public bool HasStatusText => !string.IsNullOrWhiteSpace(StatusText);

    public bool IsExpanded
    {
        get => _isExpanded;
        set => this.RaiseAndSetIfChanged(ref _isExpanded, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set => this.RaiseAndSetIfChanged(ref _isActive, value);
    }
}

public partial class ProfilesViewModel : MyReactiveObject
{
    public Interaction<string, bool> ShowYesNoInteraction { get; } = new();
    public Interaction<ProfileItem, bool> SaveFileDialogInteraction { get; } = new();
    public Interaction<string, RxVoid> SetClipboardDataInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> ProfilesFocusInteraction { get; } = new();
    public Interaction<string, RxVoid> ShareServerInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> DispatcherRefreshServersBizInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> AdjustMainLvColWidthInteraction { get; } = new();

    public EventChannel<RxVoid> ReloadRequested { get; } = new();
    public EventChannel<RxVoid> RefreshServersRequested { get; } = new();
    public EventChannel<RxVoid> ImportFromClipboardRequested { get; } = new();

    #region private prop

    private string _serverFilter = string.Empty;
    private readonly Dictionary<string, bool> _dicHeaderSort = new();
    private SpeedtestService? _speedtestService;
    private string? _pendingSelectIndexId;
    private readonly ConcurrentDictionary<string, string> _realSpeedTextCache = new();
    private readonly ConcurrentDictionary<string, (string Message, DateTime UpdatedAt)> _activeRealSpeedTests = new();
    private readonly HashSet<string> _expandedGroupNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _groupStatusOverrides = new(StringComparer.OrdinalIgnoreCase);
    private int _activeRealSpeedSessions;
    private bool _isRealSpeedTestAllRunning;

    #endregion private prop

    #region ObservableCollection

    public BulkObservableCollection<ProfileItemModel> ProfileItems { get; } = [];

    public BulkObservableCollection<ProfileGroupModel> GroupedProfileItems { get; } = [];

    public BulkObservableCollection<ProfileItemModel> NoticeItems { get; } = [];

    public BulkObservableCollection<SubItem> SubItems { get; } = [];

    [Reactive]
    public partial ProfileItemModel SelectedProfile { get; set; }

    public IList<ProfileItemModel> SelectedProfiles { get; set; }

    [Reactive]
    public partial SubItem SelectedSub { get; set; }

    [Reactive]
    public partial SubItem SelectedMoveToGroup { get; set; }

    [Reactive]
    public partial string ServerFilter { get; set; }

    [Reactive]
    public partial bool IsMinimalUi { get; set; }

    [Reactive]
    public partial bool IsEmptyProfiles { get; set; }

    [Reactive]
    public partial bool HasNotices { get; set; }

    #endregion ObservableCollection

    #region Menu

    //servers delete
    public ReactiveCommand<RxVoid, RxVoid> EditServerCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> RemoveServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RemoveDuplicateServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> CopyServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SetDefaultServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> ShareServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> GenGroupAllServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> GenGroupRegionServerCmd { get; }

    //servers move
    public ReactiveCommand<RxVoid, RxVoid> MoveTopCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> MoveUpCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> MoveDownCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> MoveBottomCmd { get; }
    public ReactiveCommand<SubItem, RxVoid> MoveToGroupCmd { get; }

    //servers ping
    public ReactiveCommand<RxVoid, RxVoid> MixedTestServerCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> TcpingServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RealPingServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> UdpTestServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SpeedServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SortServerResultCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RemoveInvalidServerResultCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> FastRealPingCmd { get; }

    //minimal ui & real speedtest
    public ReactiveCommand<RxVoid, RxVoid> ToggleMinimalUiCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> ImportFromClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RealSpeedTestAllCmd { get; }
    public ReactiveCommand<ProfileGroupModel, RxVoid> ToggleGroupExpandCmd { get; }
    public ReactiveCommand<ProfileGroupModel, RxVoid> PlaySystemProxyByGroupCmd { get; }
    public ReactiveCommand<ProfileGroupModel, RxVoid> PlayTunModeByGroupCmd { get; }
    public ReactiveCommand<ProfileGroupModel, RxVoid> DisconnectGroupCmd { get; }
    public ReactiveCommand<ProfileItemModel, RxVoid> RealSpeedTestSingleCmd { get; }
    public ReactiveCommand<ProfileItemModel, RxVoid> SetDefaultServerByItemCmd { get; }
    public ReactiveCommand<ProfileItemModel, RxVoid> PlaySystemProxyByItemCmd { get; }
    public ReactiveCommand<ProfileItemModel, RxVoid> PlayTunModeByItemCmd { get; }
    public ReactiveCommand<ProfileItemModel, RxVoid> EditServerByItemCmd { get; }
    public ReactiveCommand<ProfileItemModel, RxVoid> ShareServerByItemCmd { get; }
    public ReactiveCommand<ProfileItemModel, RxVoid> RemoveServerByItemCmd { get; }

    //servers export
    public ReactiveCommand<RxVoid, RxVoid> Export2ClientConfigCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> Export2ClientConfigClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> Export2ShareUrlCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> Export2ShareUrlBase64Cmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> Export2InnerUriCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> AddSubCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> EditSubCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> DeleteSubCmd { get; }

    #endregion Menu

    #region Init

    public ProfilesViewModel()
    {
        _config = ConfigTextHandler.Config;
        IsMinimalUi = true;
        IsEmptyProfiles = true;

        #region WhenAnyValue && ReactiveCommand

        var canEditRemove = this.WhenAnyValue(
           x => x.SelectedProfile,
           selectedSource => selectedSource != null && !selectedSource.IndexId.IsNullOrEmpty());

        this.WhenAnyValue(x => x.SelectedSub)
            .Where(y => y != null && !y.Remarks.IsNullOrEmpty() && _config.SubIndexId != y.Id)
            .SubscribeAsync(async _ => await SubSelectedChangedAsync());
        this.WhenAnyValue(x => x.SelectedMoveToGroup)
            .Where(y => y != null && !y.Remarks.IsNullOrEmpty())
            .SubscribeAsync(async _ => await MoveToGroup());

        this.WhenAnyValue(x => x.ServerFilter)
            .Where(y => y != null && _serverFilter != y)
            .SubscribeAsync(async _ => await ServerFilterChanged());

        //servers delete
        EditServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await EditServerAsync();
        }, canEditRemove);
        RemoveServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RemoveServerAsync();
        }, canEditRemove);
        RemoveDuplicateServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RemoveDuplicateServer();
        });
        CopyServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await CopyServer();
        }, canEditRemove);
        SetDefaultServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SetDefaultServer();
        }, canEditRemove);
        ShareServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ShareServerAsync();
        }, canEditRemove);
        GenGroupAllServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await GenGroupAllServer();
        }, canEditRemove);
        GenGroupRegionServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await GenGroupRegionServer();
        }, canEditRemove);

        //servers move
        MoveTopCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Top);
        }, canEditRemove);
        MoveUpCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Up);
        }, canEditRemove);
        MoveDownCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Down);
        }, canEditRemove);
        MoveBottomCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Bottom);
        }, canEditRemove);
        MoveToGroupCmd = ReactiveCommand.CreateFromTask<SubItem>(async sub =>
        {
            SelectedMoveToGroup = sub;
        });

        //servers ping
        FastRealPingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.FastRealping);
        });
        MixedTestServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Mixedtest);
        });
        TcpingServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Tcping);
        }, canEditRemove);
        RealPingServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Realping);
        }, canEditRemove);
        UdpTestServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.UdpTest);
        }, canEditRemove);
        SpeedServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Speedtest);
        }, canEditRemove);
        SortServerResultCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SortServer(nameof(EServerColName.DelayVal));
        });
        RemoveInvalidServerResultCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RemoveInvalidServerResult();
        });

        //minimal ui & real speedtest
        ToggleMinimalUiCmd = ReactiveCommand.Create(() =>
        {
            IsMinimalUi = !IsMinimalUi;
        });
        ImportFromClipboardCmd = ReactiveCommand.Create(() =>
        {
            ImportFromClipboardRequested.Publish();
        });
        RealSpeedTestAllCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RunRealSpeedTestAllAsync();
        });
        ToggleGroupExpandCmd = ReactiveCommand.Create<ProfileGroupModel>(group =>
        {
            if (group == null) return;
            group.IsExpanded = !group.IsExpanded;
            if (group.IsExpanded)
            {
                _expandedGroupNames.Add(group.GroupName);
            }
            else
            {
                _expandedGroupNames.Remove(group.GroupName);
            }
        });
        PlaySystemProxyByGroupCmd = ReactiveCommand.CreateFromTask<ProfileGroupModel>(async group =>
        {
            await QuickConnectGroupAsync(group, isTunMode: false);
        });
        PlayTunModeByGroupCmd = ReactiveCommand.CreateFromTask<ProfileGroupModel>(async group =>
        {
            await QuickConnectGroupAsync(group, isTunMode: true);
        });
        DisconnectGroupCmd = ReactiveCommand.Create<ProfileGroupModel>(group =>
        {
            StatusBarViewModel.Instance.EnableTun = false;
            AppEvents.SysProxyChangeRequested.Publish(ESysProxyType.ForcedClear);
            _groupStatusOverrides.Clear();
            foreach (var g in GroupedProfileItems)
            {
                g.StatusText = string.Empty;
            }
        });
        RealSpeedTestSingleCmd = ReactiveCommand.Create<ProfileItemModel>(item =>
        {
            _ = RunRealSpeedTestSingleAsync(item);
        });
        SetDefaultServerByItemCmd = ReactiveCommand.CreateFromTask<ProfileItemModel>(async item =>
        {
            if (item != null) await SetDefaultServer(item.IndexId);
        });
        PlaySystemProxyByItemCmd = ReactiveCommand.CreateFromTask<ProfileItemModel>(async item =>
        {
            if (item == null) return;
            await SetDefaultServer(item.IndexId);
            AppEvents.SysProxyChangeRequested.Publish(ESysProxyType.ForcedChange);
        });
        PlayTunModeByItemCmd = ReactiveCommand.CreateFromTask<ProfileItemModel>(async item =>
        {
            if (item == null) return;
            await SetDefaultServer(item.IndexId);
            AppEvents.SysProxyChangeRequested.Publish(ESysProxyType.ForcedClear);
            StatusBarViewModel.Instance.EnableTun = true;
        });
        EditServerByItemCmd = ReactiveCommand.CreateFromTask<ProfileItemModel>(async item =>
        {
            if (item != null)
            {
                SelectedProfile = item;
                await EditServerAsync();
            }
        });
        ShareServerByItemCmd = ReactiveCommand.CreateFromTask<ProfileItemModel>(async item =>
        {
            if (item != null)
            {
                SelectedProfile = item;
                await ShareServerAsync();
            }
        });
        RemoveServerByItemCmd = ReactiveCommand.CreateFromTask<ProfileItemModel>(async item =>
        {
            if (item != null)
            {
                SelectedProfile = item;
                SelectedProfiles = [item];
                await RemoveServerAsync();
            }
        });

        //servers export
        Export2ClientConfigCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ClientConfigAsync(false);
        }, canEditRemove);
        Export2ClientConfigClipboardCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ClientConfigAsync(true);
        }, canEditRemove);
        Export2ShareUrlCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ShareUrlAsync(false);
        }, canEditRemove);
        Export2ShareUrlBase64Cmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ShareUrlAsync(true);
        }, canEditRemove);
        Export2InnerUriCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2InnerUrlAsync();
        }, canEditRemove);

        //Subscription
        AddSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await EditSubAsync(true);
        });
        EditSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await EditSubAsync(false);
        });
        DeleteSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await DeleteSubAsync();
        });

        #endregion WhenAnyValue && ReactiveCommand

        #region AppEvents

        AppEvents.DispatcherStatisticsRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async result => await UpdateStatistics(result));

        #endregion AppEvents

        _ = Init();
    }

    private async Task Init()
    {
        SelectedProfile = new();
        SelectedSub = new();
        SelectedMoveToGroup = new();

        await RefreshSubscriptions();
        //await RefreshServers();
    }

    #endregion Init

    #region Actions

    private void Reload()
    {
        ReloadRequested.Publish();
    }

    private static string ExtractGroupName(string? remarks)
    {
        if (string.IsNullOrWhiteSpace(remarks))
        {
            return "Other";
        }

        var trimmed = remarks.Trim();
        var match = Regex.Match(trimmed, @"^(.*?)\s+C\d+\b", RegexOptions.IgnoreCase);
        if (match.Success && !string.IsNullOrWhiteSpace(match.Groups[1].Value))
        {
            return match.Groups[1].Value.Trim();
        }

        var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 1 ? parts[0] : trimmed;
    }

    private static bool IsNoticeProfile(ProfileItemModel? item)
    {
        return item != null && string.Equals(item.Address?.Trim(), "1111", StringComparison.OrdinalIgnoreCase);
    }

    private void RebuildGroupedProfiles(IEnumerable<ProfileItemModel> items)
    {
        var itemList = items.ToList();
        var notices = itemList.Where(IsNoticeProfile).ToList();
        NoticeItems.ReplaceRange(notices);
        HasNotices = notices.Count > 0;

        var groups = itemList
            .Where(item => !IsNoticeProfile(item))
            .GroupBy(item => ExtractGroupName(item.Remarks), StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var groupList = g.ToList();
                var activeItem = groupList.FirstOrDefault(x => x.IsActive);
                var statusText = string.Empty;
                if (_groupStatusOverrides.TryGetValue(g.Key, out var overrideStatus))
                {
                    statusText = overrideStatus;
                }
                else if (activeItem != null)
                {
                    statusText = $"Connected to {activeItem.Remarks}";
                }

                var model = new ProfileGroupModel
                {
                    GroupName = g.Key,
                    IsActive = activeItem != null,
                    ActiveSummary = activeItem != null ? activeItem.Remarks : string.Empty,
                    StatusText = statusText,
                    IsExpanded = _expandedGroupNames.Contains(g.Key)
                };
                foreach (var item in groupList)
                {
                    model.Items.Add(item);
                }
                return model;
            })
            .ToList();

        GroupedProfileItems.ReplaceRange(groups);
    }

    private static bool IsTestingSpeedText(string? text)
    {
        return !string.IsNullOrWhiteSpace(text)
            && (text.Contains("Testing", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Starting", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsRealSpeedInProgressText(string? text)
    {
        return !string.IsNullOrWhiteSpace(text)
            && (text.Contains("Testing DL", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Testing UL", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsFailureSpeedText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        return text.StartsWith("-")
            || text.Equals("0", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Fail", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Error", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Timeout", StringComparison.OrdinalIgnoreCase);
    }

    private void MarkRealSpeedFailed(string indexId)
    {
        _activeRealSpeedTests.TryRemove(indexId, out _);
        _realSpeedTextCache[indexId] = "Failed";

        var item = ProfileItems.FirstOrDefault(it => it.IndexId == indexId);
        if (item != null)
        {
            item.SpeedVal = "Failed";
            if (item.Delay <= 0)
            {
                item.Delay = -1;
                item.DelayVal = "-1";
            }
        }
    }

    private async Task WatchRealSpeedTestTimeoutAsync(string indexId, DateTime startedAt, TimeSpan timeout)
    {
        await Task.Delay(timeout);
        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            if (_activeRealSpeedTests.TryGetValue(indexId, out var current) && current.UpdatedAt == startedAt)
            {
                MarkRealSpeedFailed(indexId);
            }
        });
    }

    private string ResolveSpeedVal(string indexId, decimal speed, string? message)
    {
        if (_activeRealSpeedTests.TryGetValue(indexId, out var activeEntry))
        {
            return activeEntry.Message;
        }

        if (_realSpeedTextCache.TryGetValue(indexId, out var cachedText))
        {
            return cachedText;
        }

        if (speed > 0)
        {
            return $"{speed:F2} Mbps";
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            if (IsTestingSpeedText(message))
            {
                return "Failed";
            }
            return message;
        }

        return string.Empty;
    }

    public async Task SetSpeedTestResult(SpeedTestResult result)
    {
        if (result.IndexId.IsNullOrEmpty())
        {
            NoticeManager.Instance.SendMessageEx(result.Delay);
            NoticeManager.Instance.Enqueue(result.Delay);
            return;
        }

        var item = ProfileItems.FirstOrDefault(it => it.IndexId == result.IndexId);
        var delayFailed = false;

        if (result.Delay.IsNotEmpty())
        {
            var delayVal = result.Delay.ToInt();
            if (delayVal <= 0)
            {
                delayFailed = true;
            }
            if (item != null)
            {
                item.Delay = delayVal;
                item.DelayVal = result.Delay ?? string.Empty;
            }
        }

        if (result.Speed.IsNotEmpty())
        {
            var speedText = result.Speed ?? string.Empty;
            if (IsTestingSpeedText(speedText))
            {
                // Ignore late Testing DL/UL updates from timed-out real speedtests
                if (IsRealSpeedInProgressText(speedText) && Volatile.Read(ref _activeRealSpeedSessions) <= 0)
                {
                    return;
                }

                var now = DateTime.UtcNow;
                _activeRealSpeedTests[result.IndexId] = (speedText, now);
                if (item != null)
                {
                    item.SpeedVal = speedText;
                }
                _ = WatchRealSpeedTestTimeoutAsync(result.IndexId, now, TimeSpan.FromSeconds(35));
            }
            else
            {
                _activeRealSpeedTests.TryRemove(result.IndexId, out _);
                _realSpeedTextCache[result.IndexId] = speedText;
                if (item != null)
                {
                    item.SpeedVal = speedText;
                }
            }
        }
        else if (delayFailed && _activeRealSpeedTests.ContainsKey(result.IndexId))
        {
            MarkRealSpeedFailed(result.IndexId);
        }

        if (result.IpInfo.IsNotEmpty() && item != null)
        {
            item.IpInfo = result.IpInfo ?? string.Empty;
        }
        await Task.CompletedTask;
    }

    public async Task UpdateStatistics(ServerSpeedItem update)
    {
        if (!_config.GuiItem.EnableStatistics
            || (update.ProxyUp + update.ProxyDown) <= 0
            || DateTime.Now.Second % 3 != 0)
        {
            return;
        }

        try
        {
            var item = ProfileItems.FirstOrDefault(it => it.IndexId == update.IndexId);
            if (item != null)
            {
                item.TodayDown = Utils.HumanFy(update.TodayDown);
                item.TodayUp = Utils.HumanFy(update.TodayUp);
                item.TotalDown = Utils.HumanFy(update.TotalDown);
                item.TotalUp = Utils.HumanFy(update.TotalUp);
            }
        }
        catch
        {
        }
        await Task.CompletedTask;
    }

    #endregion Actions

    #region Servers && Groups

    private async Task SubSelectedChangedAsync()
    {
        _config.SubIndexId = SelectedSub?.Id;

        await RefreshServers();

        await ProfilesFocusInteraction.HandleSafe(RxVoid.Default);
    }

    private async Task ServerFilterChanged()
    {
        _serverFilter = ServerFilter;
        if (_serverFilter.IsNullOrEmpty())
        {
            await RefreshServers();
        }
    }

    public async Task RefreshServers()
    {
        RefreshServersRequested.Publish();

        // await Task.Delay(200);

        await Task.CompletedTask;
    }

    public async Task RefreshServersBiz()
    {
        var lstModel = await GetProfileItemsEx(_config.SubIndexId, _serverFilter);

        ProfileItems.ReplaceRange(lstModel ?? []);
        RebuildGroupedProfiles(lstModel ?? []);
        IsEmptyProfiles = ProfileItems.Count == 0;
        if (lstModel?.Count > 0)
        {
            ProfileItemModel? selected = null;
            if (!_pendingSelectIndexId.IsNullOrEmpty())
            {
                selected = lstModel.FirstOrDefault(t => t.IndexId == _pendingSelectIndexId);
                _pendingSelectIndexId = null;
            }
            selected ??= lstModel.FirstOrDefault(t => t.IndexId == _config.IndexId);
            SelectedProfile = selected ?? lstModel.First();
        }

        await DispatcherRefreshServersBizInteraction.HandleSafe(RxVoid.Default);
    }

    public async Task RefreshSubscriptions()
    {
        var subItems = await ConfigDbQuery.SubItems();
        subItems.Insert(0, new SubItem { Remarks = ResUI.AllGroupServers });

        SubItems.ReplaceRange(subItems);

        SelectedSub = (_config.SubIndexId.IsNotEmpty()
                        ? subItems.FirstOrDefault(t => t.Id == _config.SubIndexId)
                        : null) ?? subItems.FirstOrDefault();
    }

    public async Task AdjustMainLvColWidth()
    {
        await AdjustMainLvColWidthInteraction.HandleSafe(RxVoid.Default);
    }

    private async Task<List<ProfileItemModel>?> GetProfileItemsEx(string subid, string filter)
    {
        var lstModel = await ConfigDbQuery.ProfileModels(_config.SubIndexId, filter);

        await ConfigTextHandler.SetDefaultServer(lstModel);

        var lstServerStat = (_config.GuiItem.EnableStatistics ? StatisticsManager.Instance.ServerStat : null) ?? [];
        var lstProfileExs = await ProfileExManager.Instance.GetProfileExs();
        lstModel = (from t in lstModel
                    join t2 in lstServerStat on t.IndexId equals t2.IndexId into t2b
                    from t22 in t2b.DefaultIfEmpty()
                    join t3 in lstProfileExs on t.IndexId equals t3.IndexId into t3b
                    from t33 in t3b.DefaultIfEmpty()
                    select new ProfileItemModel
                    {
                        IndexId = t.IndexId,
                        ConfigType = t.ConfigType,
                        Remarks = t.Remarks,
                        Address = t.Address,
                        Port = t.Port,
                        //Security = t.Security,
                        Network = t.Network,
                        StreamSecurity = t.StreamSecurity,
                        Subid = t.Subid,
                        SubRemarks = t.SubRemarks,
                        IsActive = t.IndexId == _config.IndexId,
                        Sort = t33?.Sort ?? 0,
                        Delay = t33?.Delay ?? 0,
                        Speed = t33?.Speed ?? 0,
                        DelayVal = t33?.Delay != 0 ? $"{t33?.Delay}" : string.Empty,
                        SpeedVal = ResolveSpeedVal(t.IndexId, t33?.Speed ?? 0, t33?.Message),
                        IpInfo = t33?.IpInfo ?? string.Empty,
                        TodayDown = t22 == null ? "" : Utils.HumanFy(t22.TodayDown),
                        TodayUp = t22 == null ? "" : Utils.HumanFy(t22.TodayUp),
                        TotalDown = t22 == null ? "" : Utils.HumanFy(t22.TotalDown),
                        TotalUp = t22 == null ? "" : Utils.HumanFy(t22.TotalUp)
                    }).OrderBy(t => t.Sort).ToList();

        return lstModel;
    }

    #endregion Servers && Groups

    #region Add Servers

    private async Task<List<ProfileItem>?> GetProfileItems(bool latest)
    {
        var lstSelected = new List<ProfileItem>();
        if (SelectedProfiles == null || SelectedProfiles.Count <= 0)
        {
            return null;
        }

        var orderProfiles = SelectedProfiles?.OrderBy(t => t.Sort).ToList();
        if (latest)
        {
            lstSelected.AddRange(await ConfigDbQuery.GetProfileItemsOrderedByIndexIds(orderProfiles.Select(sp => sp?.IndexId)));
        }
        else
        {
            lstSelected = JsonUtils.Deserialize<List<ProfileItem>>(JsonUtils.Serialize(orderProfiles));
        }

        return lstSelected;
    }

    public async Task EditServerAsync()
    {
        if (string.IsNullOrEmpty(SelectedProfile?.IndexId))
        {
            return;
        }
        var item = await ConfigDbQuery.GetProfileItem(SelectedProfile.IndexId);
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }
        var eConfigType = item.ConfigType;

        bool? ret = false;
        if (eConfigType is EConfigType.Custom or EConfigType.Outbound)
        {
            var addServer2ViewModel = new AddServer2ViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addServer2ViewModel);
        }
        else if (eConfigType.IsGroupType())
        {
            var addGroupServerViewModel = new AddGroupServerViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addGroupServerViewModel);
        }
        else
        {
            var addServerViewModel = new AddServerViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addServerViewModel);
        }
        if (ret == true)
        {
            await RefreshServers();
            if (item.IndexId == _config.IndexId)
            {
                Reload();
            }
        }
    }

    public async Task RemoveServerAsync()
    {
        var lstSelected = await GetProfileItems(true);
        if (lstSelected == null)
        {
            return;
        }
        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }
        var exists = lstSelected.Exists(t => t.IndexId == _config.IndexId);

        await ConfigDbHandler.RemoveServers(lstSelected);
        NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
        if (lstSelected.Count == ProfileItems.Count)
        {
            ProfileItems.Clear();
            GroupedProfileItems.Clear();
            NoticeItems.Clear();
            HasNotices = false;
            IsEmptyProfiles = true;
        }
        await RefreshServers();
        if (exists)
        {
            Reload();
        }
    }

    private async Task RemoveDuplicateServer()
    {
        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }

        var tuple = await ConfigDbHandler.DedupServerList(_config.SubIndexId);
        if (tuple.Item1 > 0 || tuple.Item2 > 0)
        {
            await RefreshServers();
            Reload();
        }
        NoticeManager.Instance.Enqueue(string.Format(ResUI.RemoveDuplicateServerResult, tuple.Item1, tuple.Item2));
    }

    private async Task CopyServer()
    {
        var lstSelected = await GetProfileItems(false);
        if (lstSelected == null)
        {
            return;
        }
        if (await ConfigDbHandler.CopyServer(lstSelected) == 0)
        {
            await RefreshServers();
            NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
        }
    }

    public async Task SetDefaultServer()
    {
        if (string.IsNullOrEmpty(SelectedProfile?.IndexId))
        {
            return;
        }
        await SetDefaultServer(SelectedProfile.IndexId);
    }

    public async Task SetDefaultServer(string? indexId)
    {
        if (indexId.IsNullOrEmpty())
        {
            return;
        }
        if (indexId == _config.IndexId)
        {
            return;
        }
        var item = await ConfigDbQuery.GetProfileItem(indexId);
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }

        if (await ConfigTextHandler.SetDefaultServerIndex(indexId) == 0)
        {
            await RefreshServers();
            Reload();
        }
    }

    public async Task ShareServerAsync()
    {
        var item = await ConfigDbQuery.GetProfileItem(SelectedProfile.IndexId);
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }
        var url = FmtHandler.GetShareUri(item);
        if (url.IsNullOrEmpty())
        {
            return;
        }

        await ShareServerInteraction.HandleSafe(url);
    }

    private async Task GenGroupAllServer()
    {
        var ret = await ConfigDbHandler.AddGroupAllServer(SelectedSub);
        if (ret.Success != true)
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
            return;
        }
        _pendingSelectIndexId = ret.Data?.ToString();
        await RefreshServers();
    }

    private async Task GenGroupRegionServer()
    {
        var ret = await ConfigDbHandler.AddGroupRegionServer(SelectedSub);
        if (ret.Success != true)
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
            return;
        }
        var indexIdList = ret.Data as List<string>;
        _pendingSelectIndexId = indexIdList?.FirstOrDefault();
        await RefreshServers();
    }

    public async Task SortServer(string colName)
    {
        if (colName.IsNullOrEmpty())
        {
            return;
        }

        _dicHeaderSort.TryAdd(colName, true);
        _dicHeaderSort.TryGetValue(colName, out var asc);
        if (await ConfigDbHandler.SortServers(_config.SubIndexId, colName, asc) != 0)
        {
            return;
        }
        _dicHeaderSort[colName] = !asc;
        await RefreshServers();
    }

    public async Task RemoveInvalidServerResult()
    {
        foreach (var kvp in _realSpeedTextCache.Where(x => IsFailureSpeedText(x.Value)).ToList())
        {
            _realSpeedTextCache.TryRemove(kvp.Key, out _);
        }
        var count = await ConfigDbHandler.RemoveInvalidServerResult(_config.SubIndexId);
        await RefreshServers();
        NoticeManager.Instance.Enqueue(string.Format(ResUI.RemoveInvalidServerResultTip, count));
    }

    //move server
    private async Task MoveToGroup()
    {
        var lstSelected = await GetProfileItems(true);
        if (lstSelected == null)
        {
            return;
        }

        await ConfigDbHandler.MoveToGroup(lstSelected, SelectedMoveToGroup.Id);
        NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);

        await RefreshServers();
        SelectedMoveToGroup = null;
        SelectedMoveToGroup = new();
    }

    public async Task MoveServer(EMove eMove)
    {
        var lstProfile = ProfileItems?.Select(t => t.IndexId).ToList() ?? [];
        var index = lstProfile.IndexOf(SelectedProfile.IndexId);
        if (index < 0)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }

        if (await ConfigDbHandler.MoveServer(lstProfile, index, eMove) == 0)
        {
            await RefreshServers();
        }
    }

    public async Task MoveServerTo(int startIndex, ProfileItemModel targetItem)
    {
        var targetIndex = ProfileItems.IndexOf(targetItem);
        if (startIndex >= 0 && targetIndex >= 0 && startIndex != targetIndex)
        {
            var lstProfile = ProfileItems?.Select(t => t.IndexId).ToList() ?? [];
            if (await ConfigDbHandler.MoveServer(lstProfile, startIndex, EMove.Position, targetIndex) == 0)
            {
                await RefreshServers();
            }
        }
    }

    public async Task MoveServersTo(
        IReadOnlyList<int> sourceIndices,
        int insertIndex)
    {
        if (sourceIndices.Count == 0 ||
            insertIndex < 0 ||
            insertIndex > ProfileItems.Count)
        {
            return;
        }

        var orderedProfileIds = ProfileItems
            .Select(item => item.IndexId)
            .ToList();

        var result = await ConfigDbHandler.MoveServersTo(
            orderedProfileIds,
            sourceIndices,
            insertIndex);

        if (result == 0)
        {
            await RefreshServers();
        }
    }

    public async Task ServerSpeedtest(ESpeedActionType actionType)
    {
        List<ProfileItem>? lstSelected;
        if (actionType is ESpeedActionType.Mixedtest or ESpeedActionType.FastRealping)
        {
            if (actionType == ESpeedActionType.FastRealping)
            {
                actionType = ESpeedActionType.Realping;
            }

            lstSelected = JsonUtils.Deserialize<List<ProfileItem>>(JsonUtils.Serialize(ProfileItems?.OrderBy(t => t.Sort).ToList()));
        }
        else
        {
            lstSelected = await GetProfileItems(false);
        }

        if (lstSelected is null || lstSelected.Count <= 0)
        {
            return;
        }

        _speedtestService ??= new SpeedtestService(_config, async (SpeedTestResult result) =>
        {
            RxSchedulers.MainThreadScheduler.Schedule(() =>
            {
                _ = SetSpeedTestResult(result);
            });
            await Task.CompletedTask;
        });
        _speedtestService?.RunLoop(actionType, lstSelected);
    }

    public void ServerSpeedtestStop()
    {
        _speedtestService?.ExitLoop();
    }

    private SpeedtestService GetOrCreateSpeedtestService()
    {
        _speedtestService ??= new SpeedtestService(_config, async (SpeedTestResult result) =>
        {
            RxSchedulers.MainThreadScheduler.Schedule(() =>
            {
                _ = SetSpeedTestResult(result);
            });
            await Task.CompletedTask;
        });
        return _speedtestService;
    }

    public async Task RunRealSpeedTestSingleAsync(ProfileItemModel? item)
    {
        if (item == null || item.IndexId.IsNullOrEmpty()) return;
        var profile = await ConfigDbQuery.GetProfileItem(item.IndexId);
        if (profile == null) return;

        var indexId = item.IndexId;
        var startTime = DateTime.UtcNow;
        Interlocked.Increment(ref _activeRealSpeedSessions);
        _activeRealSpeedTests[indexId] = ("Testing...", startTime);
        item.SpeedVal = "Testing...";

        try
        {
            var testTask = GetOrCreateSpeedtestService().RunRealSpeedTestAsync([profile], 1);
            var completed = await Task.WhenAny(testTask, Task.Delay(TimeSpan.FromSeconds(25)));
            if (completed == testTask)
            {
                await testTask;
            }
        }
        catch
        {
        }
        finally
        {
            Interlocked.Decrement(ref _activeRealSpeedSessions);
            if (_activeRealSpeedTests.TryGetValue(indexId, out var current) && current.UpdatedAt == startTime)
            {
                MarkRealSpeedFailed(indexId);
            }
            else if (_activeRealSpeedTests.ContainsKey(indexId))
            {
                MarkRealSpeedFailed(indexId);
            }
        }
    }

    public async Task RunRealSpeedTestAllAsync()
    {
        if (_isRealSpeedTestAllRunning)
        {
            NoticeManager.Instance.Enqueue("Real Speedtest is already running.");
            return;
        }

        var lstSelected = JsonUtils.Deserialize<List<ProfileItem>>(JsonUtils.Serialize(ProfileItems?.OrderBy(t => t.Sort).ToList()));
        if (lstSelected is null || lstSelected.Count <= 0) return;

        _isRealSpeedTestAllRunning = true;
        Interlocked.Increment(ref _activeRealSpeedSessions);

        try
        {
            var testTask = GetOrCreateSpeedtestService().RunRealSpeedTestAsync(lstSelected, 2);
            await Task.WhenAny(testTask, Task.Delay(TimeSpan.FromSeconds(120)));
        }
        catch
        {
        }
        finally
        {
            _isRealSpeedTestAllRunning = false;
            Interlocked.Decrement(ref _activeRealSpeedSessions);

            // Clean up any items stuck in "Testing..." state after completion or timeout
            if (Volatile.Read(ref _activeRealSpeedSessions) <= 0)
            {
                foreach (var stuckId in _activeRealSpeedTests.Keys.ToList())
                {
                    MarkRealSpeedFailed(stuckId);
                }
            }
        }
    }

    private static bool IsGoodRealSpeedResult(string? speedText)
    {
        if (string.IsNullOrWhiteSpace(speedText)) return false;
        if (IsTestingSpeedText(speedText) || IsFailureSpeedText(speedText)) return false;

        var dlMatch = Regex.Match(speedText, @"DL:\s*(\d+(?:\.\d+)?)", RegexOptions.IgnoreCase);
        var ulMatch = Regex.Match(speedText, @"UL:\s*(\d+(?:\.\d+)?)", RegexOptions.IgnoreCase);
        if (dlMatch.Success && ulMatch.Success)
        {
            return double.TryParse(dlMatch.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var dl) && dl > 0
                && double.TryParse(ulMatch.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var ul) && ul > 0;
        }

        var numMatch = Regex.Match(speedText, @"\d+(?:\.\d+)?");
        return numMatch.Success
            && double.TryParse(numMatch.Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var val)
            && val > 0;
    }

    public async Task QuickConnectGroupAsync(ProfileGroupModel? group, bool isTunMode)
    {
        if (group == null || group.Items.Count == 0)
        {
            return;
        }

        var groupName = group.GroupName;
        var items = group.Items.ToList();
        var profiles = new List<ProfileItem>();
        var previousSpeedVals = new Dictionary<string, string>();
        var startTime = DateTime.UtcNow;

        foreach (var item in items)
        {
            if (item.IndexId.IsNullOrEmpty()) continue;
            var profile = await ConfigDbQuery.GetProfileItem(item.IndexId);
            if (profile != null)
            {
                profiles.Add(profile);
                previousSpeedVals[item.IndexId] = item.SpeedVal;
                _activeRealSpeedTests[item.IndexId] = ("Testing...", startTime);
                item.SpeedVal = "Testing...";
            }
        }

        if (profiles.Count == 0)
        {
            return;
        }

        _groupStatusOverrides[groupName] = "Testing...";
        group.StatusText = "Testing...";

        var pendingIds = new ConcurrentDictionary<string, byte>(
            profiles.ToDictionary(p => p.IndexId, _ => (byte)0));
        var finishedIds = new ConcurrentDictionary<string, byte>();
        var profileById = profiles.ToDictionary(p => p.IndexId);
        var winnerTcs = new TaskCompletionSource<ProfileItem?>(TaskCreationOptions.RunContinuationsAsynchronously);

        var groupSpeedtestService = new SpeedtestService(_config, async (SpeedTestResult result) =>
        {
            RxSchedulers.MainThreadScheduler.Schedule(() =>
            {
                _ = SetSpeedTestResult(result);
            });

            if (result.IndexId.IsNullOrEmpty())
            {
                await Task.CompletedTask;
                return;
            }

            if (result.Speed.IsNotEmpty())
            {
                var speedText = result.Speed ?? string.Empty;
                if (IsGoodRealSpeedResult(speedText) && profileById.TryGetValue(result.IndexId, out var matched))
                {
                    finishedIds[result.IndexId] = 0;
                    pendingIds.TryRemove(result.IndexId, out _);
                    winnerTcs.TrySetResult(matched);
                }
                else if (IsFailureSpeedText(speedText))
                {
                    finishedIds[result.IndexId] = 0;
                    pendingIds.TryRemove(result.IndexId, out _);
                    if (pendingIds.IsEmpty)
                    {
                        winnerTcs.TrySetResult(null);
                    }
                }
            }
            else if (result.Delay.IsNotEmpty() && result.Delay.ToInt() <= 0)
            {
                finishedIds[result.IndexId] = 0;
                pendingIds.TryRemove(result.IndexId, out _);
                if (pendingIds.IsEmpty)
                {
                    winnerTcs.TrySetResult(null);
                }
            }

            await Task.CompletedTask;
        });

        Interlocked.Increment(ref _activeRealSpeedSessions);
        try
        {
            var concurrency = Math.Min(profiles.Count, 4);
            var testTask = groupSpeedtestService.RunRealSpeedTestAsync(profiles, concurrency);
            var completed = await Task.WhenAny(winnerTcs.Task, testTask, Task.Delay(TimeSpan.FromSeconds(35)));
            if (completed == testTask && !winnerTcs.Task.IsCompleted)
            {
                await Task.Delay(150);
            }
        }
        catch
        {
        }
        finally
        {
            groupSpeedtestService.ExitLoop();
            Interlocked.Decrement(ref _activeRealSpeedSessions);

            foreach (var item in items)
            {
                if (item.IndexId.IsNullOrEmpty() || finishedIds.ContainsKey(item.IndexId)) continue;
                _activeRealSpeedTests.TryRemove(item.IndexId, out _);
                if (previousSpeedVals.TryGetValue(item.IndexId, out var prevVal))
                {
                    item.SpeedVal = prevVal;
                }
            }
        }

        var bestProfile = winnerTcs.Task.IsCompletedSuccessfully ? winnerTcs.Task.Result : null;
        if (bestProfile == null)
        {
            _groupStatusOverrides[groupName] = "No working config";
            group.StatusText = "No working config";
            NoticeManager.Instance.Enqueue($"No working config found in {groupName}");
            return;
        }

        _groupStatusOverrides.Clear();
        _groupStatusOverrides[groupName] = $"Connected to {bestProfile.Remarks}";

        await SetDefaultServer(bestProfile.IndexId);
        if (isTunMode)
        {
            AppEvents.SysProxyChangeRequested.Publish(ESysProxyType.ForcedClear);
            StatusBarViewModel.Instance.EnableTun = true;
        }
        else
        {
            AppEvents.SysProxyChangeRequested.Publish(ESysProxyType.ForcedChange);
        }

        group.StatusText = $"Connected to {bestProfile.Remarks}";
        _groupStatusOverrides.TryRemove(groupName, out _);
    }

    private async Task Export2ClientConfigAsync(bool blClipboard)
    {
        var item = await ConfigDbQuery.GetProfileItem(SelectedProfile.IndexId);
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
            return;
        }

        var (context, validatorResult) = await CoreConfigContextBuilder.Build(_config, item);
        if (NoticeManager.Instance.NotifyValidatorResult(validatorResult) && !validatorResult.Success)
        {
            return;
        }

        if (blClipboard)
        {
            var result = await CoreConfigHandler.GenerateClientConfig(context, null);
            if (result.Success != true)
            {
                NoticeManager.Instance.Enqueue(result.Msg);
            }
            else
            {
                await SetClipboardDataInteraction.HandleSafe((string)result.Data);
                NoticeManager.Instance.SendMessage(ResUI.OperationSuccess);
            }
        }
        else
        {
            await SaveFileDialogInteraction.HandleSafe(item);
        }
    }

    public async Task Export2ClientConfigResult(string fileName, ProfileItem item)
    {
        if (fileName.IsNullOrEmpty())
        {
            return;
        }
        var (context, validatorResult) = await CoreConfigContextBuilder.Build(_config, item);
        if (NoticeManager.Instance.NotifyValidatorResult(validatorResult) && !validatorResult.Success)
        {
            return;
        }
        var result = await CoreConfigHandler.GenerateClientConfig(context, fileName);
        if (result.Success != true)
        {
            NoticeManager.Instance.Enqueue(result.Msg);
        }
        else
        {
            NoticeManager.Instance.SendMessageAndEnqueue(string.Format(ResUI.SaveClientConfigurationIn, fileName));
        }
    }

    public async Task Export2ShareUrlAsync(bool blEncode)
    {
        var lstSelected = await GetProfileItems(true);
        if (lstSelected == null)
        {
            return;
        }

        StringBuilder sb = new();
        foreach (var it in lstSelected)
        {
            var url = FmtHandler.GetShareUri(it);
            if (url.IsNullOrEmpty())
            {
                continue;
            }
            sb.Append(url);
            sb.AppendLine();
        }
        if (sb.Length > 0)
        {
            if (blEncode)
            {
                await SetClipboardDataInteraction.HandleSafe(Utils.Base64Encode(sb.ToString()));
            }
            else
            {
                await SetClipboardDataInteraction.HandleSafe(sb.ToString());
            }
            NoticeManager.Instance.SendMessage(ResUI.BatchExportURLSuccessfully);
        }
    }

    public async Task Export2InnerUrlAsync()
    {
        var lstSelected = await GetProfileItems(true);
        if (lstSelected == null)
        {
            return;
        }

        var result = string.Empty;

        await Task.Run(() =>
        {
            result = InnerFmt.ToUri(lstSelected);
        });

        if (!result.IsNullOrEmpty())
        {
            await SetClipboardDataInteraction.HandleSafe(result);
            NoticeManager.Instance.SendMessage(ResUI.BatchExportURLSuccessfully);
        }
        else
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
        }
    }

    #endregion Add Servers

    #region Subscription

    public async Task ImportFromClipboardWithTextAsync(string? clipboardText)
    {
        if (clipboardText.IsNullOrEmpty())
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
            return;
        }

        var trimmed = clipboardText.Trim();
        var lines = trimmed.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 1)
        {
            var singleLine = lines[0].Trim();
            var uri = Utils.TryUri(singleLine);
            if (uri != null && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                var existingSubs = await ConfigDbQuery.SubItems();
                var targetSub = existingSubs.FirstOrDefault(s =>
                    string.Equals(s.Url?.Trim(), singleLine, StringComparison.OrdinalIgnoreCase));

                if (targetSub == null)
                {
                    var remarks = !string.IsNullOrWhiteSpace(uri.Host)
                        ? uri.Host
                        : $"Sub-{DateTime.Now:MMdd-HHmm}";
                    targetSub = new SubItem
                    {
                        Remarks = remarks,
                        Url = singleLine,
                    };
                    if (await ConfigDbHandler.AddSubItem(targetSub) != 0)
                    {
                        NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
                        return;
                    }

                    existingSubs = await ConfigDbQuery.SubItems();
                    targetSub = existingSubs.FirstOrDefault(s =>
                        string.Equals(s.Url?.Trim(), singleLine, StringComparison.OrdinalIgnoreCase));
                }

                await RefreshSubscriptions();
                if (targetSub != null)
                {
                    _config.SubIndexId = targetSub.Id;
                    SelectedSub = SubItems.FirstOrDefault(s => s.Id == targetSub.Id) ?? SelectedSub;
                }

                NoticeManager.Instance.Enqueue("Updating subscription...");
                await Task.Run(async () =>
                {
                    var handler = new SubscriptionHandler(_config, false, async (success, msg) =>
                    {
                        NoticeManager.Instance.SendMessageEx(msg);
                        if (success)
                        {
                            await RefreshServers();
                        }
                    });
                    await handler.UpdateProcess(targetSub?.Id ?? string.Empty);
                });

                await RefreshServers();
                return;
            }
        }

        var ret = await ConfigDbHandler.AddBatchServers(trimmed, _config.SubIndexId, false);
        if (ret > 0)
        {
            await RefreshSubscriptions();
            await RefreshServers();
            NoticeManager.Instance.Enqueue(string.Format(ResUI.SuccessfullyImportedServerViaClipboard, ret));
        }
        else
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
        }
    }

    private async Task EditSubAsync(bool blNew)
    {
        SubItem item;
        if (blNew)
        {
            item = new();
        }
        else
        {
            item = await ConfigDbQuery.GetSubItem(_config.SubIndexId);
            if (item is null)
            {
                return;
            }
        }
        var subEditViewModel = new SubEditViewModel(item);
        if (await AppManager.Instance.WindowDialog.ShowDialogAsync(subEditViewModel) == true)
        {
            await RefreshSubscriptions();
            await SubSelectedChangedAsync();
        }
    }

    private async Task DeleteSubAsync()
    {
        var item = await ConfigDbQuery.GetSubItem(_config.SubIndexId);
        if (item is null)
        {
            return;
        }

        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }
        await ConfigDbHandler.DeleteSubItem(item.Id);

        await RefreshSubscriptions();
        await SubSelectedChangedAsync();
    }

    #endregion Subscription
}
