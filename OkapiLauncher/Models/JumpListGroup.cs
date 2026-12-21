using CommunityToolkit.Mvvm.ComponentModel;
using OkapiLauncher.Contracts.Services;
using OkapiLauncher.Core.Models;

namespace OkapiLauncher.Models;

/// <summary>
/// A type of apps in the jump-list settings. <see cref="IsChecked"/> is the tri-state aggregate of its apps.
/// </summary>
public class JumpListGroup : ObservableObject
{
    private readonly IAvAppFacadeFactory _avAppFacadeFactory;
    private readonly AvType _type;

    public string Header { get; }
    public IReadOnlyList<AvAppFacade> Apps { get; }

    public JumpListGroup(string header, AvType type, IReadOnlyList<AvAppFacade> apps, IAvAppFacadeFactory avAppFacadeFactory)
    {
        Header = header;
        _type = type;
        Apps = apps;
        _avAppFacadeFactory = avAppFacadeFactory;
        foreach (var app in apps)
        {
            app.PropertyChanged += (_, e) =>
            {
                if (string.Equals(e.PropertyName, nameof(AvAppFacade.IncludeInJumplist), StringComparison.Ordinal))
                {
                    OnPropertyChanged(nameof(IsChecked));
                }
            };
        }
    }

    public bool? IsChecked
    {
        get
        {
            var included = Apps.Count(x => x.IncludeInJumplist);
            return included == 0 ? false : included == Apps.Count ? true : null;
        }
        set
        {
            // The checkbox cycles through null on click; that is treated as unchecked.
            _avAppFacadeFactory.SetJumpListInclusion(_type, value == true);
            OnPropertyChanged();
        }
    }
}
