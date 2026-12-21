using OkapiLauncher.Core.Models;
using OkapiLauncher.Core.Models.Apps;
using OkapiLauncher.Models;

namespace OkapiLauncher.Contracts.Services;
public interface IJumpListService
{
    void SetTasks(IEnumerable<AvApp> tasks);
    /// <summary>
    /// Raised after the set of included apps changed.
    /// </summary>
    event EventHandler? InclusionChanged;
    bool IsIncluded(IAvApp app);
    void SetIncluded(IAvApp app, bool included);
    /// <summary>
    /// Includes or excludes every executable app whose type has any of the given <paramref name="types"/> flags.
    /// </summary>
    void SetIncluded(AvType types, bool included);
}