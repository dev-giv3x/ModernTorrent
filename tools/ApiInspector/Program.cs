using System.Reflection;
using MonoTorrent;
using MonoTorrent.Client;

static void Print(string title, IEnumerable<MemberInfo> members)
{
    Console.WriteLine("## " + title);
    foreach (var member in members)
        Console.WriteLine(member);
    Console.WriteLine();
}

Print("ClientEngine constructors", typeof(ClientEngine).GetConstructors());
Print("ClientEngine methods", typeof(ClientEngine).GetMethods(BindingFlags.Instance | BindingFlags.Public)
    .Where(m => m.Name.Contains("Add", StringComparison.Ordinal) || m.Name.Contains("Stop", StringComparison.Ordinal)));
Print("TorrentManager properties", typeof(TorrentManager).GetProperties(BindingFlags.Instance | BindingFlags.Public)
    .Where(p => p.Name is "Monitor" or "Progress" or "State" or "Peers" or "Torrent" or "SavePath" or "Complete" or "Files"));
Print("TorrentManager methods", typeof(TorrentManager).GetMethods(BindingFlags.Instance | BindingFlags.Public)
    .Where(m => m.Name.EndsWith("Async", StringComparison.Ordinal)));
Print("EngineSettingsBuilder properties", typeof(EngineSettingsBuilder).GetProperties(BindingFlags.Instance | BindingFlags.Public));
Print("TorrentSettingsBuilder properties", typeof(TorrentSettingsBuilder).GetProperties(BindingFlags.Instance | BindingFlags.Public));
Print("MagnetLink methods", typeof(MagnetLink).GetMethods(BindingFlags.Static | BindingFlags.Public));
Print("ConnectionMonitor properties", typeof(ConnectionMonitor).GetProperties(BindingFlags.Instance | BindingFlags.Public));
Print("PeerManager properties", typeof(PeerManager).GetProperties(BindingFlags.Instance | BindingFlags.Public));
Print("Torrent properties", typeof(Torrent).GetProperties(BindingFlags.Instance | BindingFlags.Public)
    .Where(p => p.Name is "Name" or "Size" or "InfoHashes" or "Files"));
Console.WriteLine("## TorrentState values");
foreach (var value in Enum.GetValues<TorrentState>())
    Console.WriteLine(value);
