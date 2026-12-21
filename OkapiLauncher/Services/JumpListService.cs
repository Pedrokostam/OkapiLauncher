using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Shell;
using System.Xml.Linq;
using OkapiLauncher.Contracts.Services;
using OkapiLauncher.Converters;
using OkapiLauncher.Core.Models;
using OkapiLauncher.Core.Models.Apps;
using OkapiLauncher.Helpers;
using OkapiLauncher.Models;

namespace OkapiLauncher.Services;
public class JumpListService : IJumpListService
{
    private static readonly AppTypeToStringConverter _appTypeToStringConverter = new();
    internal class RecentJumpItem : JumpTask
    {
        public RecentJumpItem(RecentlyOpenedFileFacade roff) : base()
        {
            Title = Path.GetFileName(roff.FilePath);
            Arguments = roff.FilePath;
            Description = roff.FilePath;
            ApplicationPath = Environment.ProcessPath;
            CustomCategory = "Recent";
        }
    }
    private static string GetAcronym(IAvApp app)
    {
        var t = app.Type.Type;
        var b = app.Brand.Brand;
        if (t.HasFlag(AvType.DeepLearning))
        {
            return b switch
            {
                AvBrand.Aurora => $"AV Deep Learning {app.Version}",
                AvBrand.Adaptive => $"AV Deep Learning {app.Version}",
                AvBrand.FabImage => $"FI Deep Learning {app.Version}",
                _ => app.NameWithVersion,
            };
        }
        if (t == AvType.Runtime)
        {
            return b switch
            {
                AvBrand.Aurora => $"AVS Runtime {app.Version}",
                AvBrand.Adaptive => $"AVS Runtime {app.Version}",
                AvBrand.FabImage => $"FIS Runtime {app.Version}",
                _ => app.NameWithVersion,
            };
        }
        if (t == AvType.Professional)
        {
            return b switch
            {
                AvBrand.Aurora => $"AVS Professional {app.Version}",
                AvBrand.Adaptive => $"AVS Professional {app.Version}",
                AvBrand.FabImage => $"FIS Professional {app.Version}",
                _ => app.NameWithVersion,
            };
        }
        return app.NameWithVersion;
    }
    internal class AppJumpItem : JumpTask
    {
        public AppJumpItem(AvApp app, IFileAssociationService fileAssociationService, bool useCategory)
        {
            var name = GetAcronym(app);
            Title = name;
            Arguments = null;
            Description = string.Format(ResourceHelper.GetTextResource("JumplistLaunchAppDescription")!, name);
            ApplicationPath = app.Path;
            IconResourcePath = fileAssociationService.GetLocalIconPath(app.Brand, app.Type);
            if (useCategory)
            {
                CustomCategory = _appTypeToStringConverter.Convert(app.Type, typeof(string), parameter: null!, CultureInfo.InvariantCulture) as string;
            }
        }
    }
    // WPF renders a JumpTask without Title/ApplicationPath as a separator.
    internal class SeparatorJumpItem : JumpTask { }
    private const string ExcludedAppsKey = "JumpListExcludedApps";
    private bool _iconsRestored = false;
    private readonly IFileAssociationService _fileAssociationService;
    private HashSet<string> _excludedPaths = new(StringComparer.OrdinalIgnoreCase);
    private List<AvApp> _lastApps = [];
    private bool _useCategories = true;
    private bool _categoriesRejected;

    public const int RecentItemsLimit = 10;

    private static JumpList AppJumpList => JumpList.GetJumpList(App.Current);

    public event EventHandler? InclusionChanged;

    public bool IsIncluded(IAvApp app) => !_excludedPaths.Contains(app.Path);

    public void SetIncluded(IAvApp app, bool included)
    {
        if (included ? !_excludedPaths.Remove(app.Path) : !_excludedPaths.Add(app.Path))
        {
            return;
        }
        Rebuild();
        InclusionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetIncluded(AvType types, bool included)
    {
        var changed = false;
        foreach (var app in _lastApps.Where(x => x.IsExecutable && (x.Type.Type & types) != 0))
        {
            changed |= included ? _excludedPaths.Remove(app.Path) : _excludedPaths.Add(app.Path);
        }
        if (changed)
        {
            Rebuild();
            InclusionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetTasks(IEnumerable<AvApp> tasks)
    {
        _lastApps = tasks.ToList();
        Rebuild();
    }

    private void Rebuild()
    {
        if (!_iconsRestored)
        {
            _fileAssociationService.RestoreIconFiles();
            _iconsRestored = true;
        }
        var apps = _lastApps.Where(x => x.IsExecutable && IsIncluded(x)).OrderBy(x => x).ToList();
        Populate(apps);
        // Windows rejects categorized JumpTasks (InvalidItem) when "Show recently opened items in Start, Jump Lists..." is off; retry flat.
        if (_useCategories && _categoriesRejected)
        {
            _useCategories = false;
            Populate(apps);
        }
    }

    private static int FlatRank(AvApp app) => app.Type.HasFlag(AvType.DeepLearning) ? 1 : app.Type.Type == AvType.Professional ? 0 : 2;

    private void Populate(List<AvApp> sortedApps)
    {
        AppJumpList.JumpItems.RemoveAll(x => x is AppJumpItem or SeparatorJumpItem);
        if (_useCategories)
        {
            foreach (var app in sortedApps)
            {
                AppJumpList.JumpItems.Insert(0, new AppJumpItem(app, _fileAssociationService, useCategory: true));
            }
        }
        else
        {
            // The taskbar menu is truncated from the bottom, so the most important type goes first. Versions keep the order the categorized list has.
            foreach (var group in sortedApps.GroupBy(FlatRank).OrderBy(g => g.Key))
            {
                if (AppJumpList.JumpItems.OfType<AppJumpItem>().Any())
                {
                    AppJumpList.JumpItems.Add(new SeparatorJumpItem());
                }
                foreach (var app in group.Reverse())
                {
                    AppJumpList.JumpItems.Add(new AppJumpItem(app, _fileAssociationService, useCategory: false));
                }
            }
        }
        _categoriesRejected = false;
        AppJumpList.Apply();
    }

    private void InitializeData()
    {
        _excludedPaths = new HashSet<string>(
            App.Current.Properties.ReadElementList<string>(ExcludedAppsKey).OfType<string>(),
            StringComparer.OrdinalIgnoreCase);
        App.Current.Properties[ExcludedAppsKey] = _excludedPaths;
        if (_lastApps.Count > 0)
        {
            Rebuild();
        }
        InclusionChanged?.Invoke(this, EventArgs.Empty);
    }

    public JumpListService(IFileAssociationService fileAssociationService, IPersistAndRestoreService persistAndRestoreService)
    {
        _fileAssociationService = fileAssociationService;
        if (JumpList.GetJumpList(App.Current) is null)
        {
            JumpList.SetJumpList(App.Current, new JumpList());
        }
        AppJumpList.ShowFrequentCategory = false;
        AppJumpList.ShowRecentCategory = false;
        AppJumpList.JumpItemsRejected += (_, e) => _categoriesRejected |= e.RejectedItems.OfType<AppJumpItem>().Any();
        if (persistAndRestoreService.IsDataRestored)
        {
            InitializeData();
        }
        else
        {
            persistAndRestoreService.DataRestored += (_, _) => InitializeData();
        }
    }
}