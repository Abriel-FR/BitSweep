using HubWarden.Core.Modules;

namespace HubWarden.Presentation;

public sealed class ShellViewModel(IEnumerable<IFeatureModule> modules)
{
    public IReadOnlyList<ModuleViewModel> Modules { get; } =
        modules.OrderBy(m => m.Order).Select(m => new ModuleViewModel(m)).ToList();

    public ModuleViewModel? Find(string id) =>
        Modules.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.Ordinal));
}
