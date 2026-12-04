using System.Collections.ObjectModel;

namespace NoGamingLog.Core;

public sealed class Platform : ObservableObject
{
    string _name = "";

    public string Name { get => _name; set => Set(ref _name, value ?? ""); }

    public ObservableCollection<Game> Games { get; set; } = [];
}
