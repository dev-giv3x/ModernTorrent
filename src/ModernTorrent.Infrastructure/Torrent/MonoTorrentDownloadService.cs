using System.Collections.Concurrent;
using System.Net;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;
using MonoTorrent;
using MonoTorrent.Dht;
using MonoTorrent.Client;

namespace ModernTorrent.Infrastructure.Torrent;

public sealed class MonoTorrentDownloadService : ITorrentDownloadService, IDisposable
{
    private readonly IDownloadStateRepository _downloadStateRepository;
    private readonly IHistoryRepository _historyRepository;
    private readonly IStoragePathService _storagePathService;
    private readonly ISettingsRepository _settingsRepository;
    private readonly ClientEngine _engine;
    private readonly TorrentSettings _torrentSettings;
    private readonly ConcurrentDictionary<Guid, DownloadItem> _items = new();
    private readonly ConcurrentDictionary<Guid, TorrentManager> _managers = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Timer _progressTimer;

    public MonoTorrentDownloadService(
        IDownloadStateRepository downloadStateRepository,
        IHistoryRepository historyRepository,
        IStoragePathService storagePathService,
        ISettingsRepository settingsRepository)
    {
        _downloadStateRepository = downloadStateRepository;
        _historyRepository = historyRepository;
        _storagePathService = storagePathService;
        _settingsRepository = settingsRepository;

        AppDataPaths.Ensure();

        var engineSettings = new EngineSettingsBuilder
        {
            AllowPortForwarding = true,
            AutoSaveLoadDhtCache = true,
            AutoSaveLoadFastResume = true,
            AutoSaveLoadMagnetLinkMetadata = true,
            CacheDirectory = AppDataPaths.TorrentCacheDirectory,
            DhtEndPoint = new IPEndPoint(IPAddress.Any, 55123),
            MaximumDownloadRate = 0,
            MaximumUploadRate = 0,
            MaximumConnections = 300,
            MaximumHalfOpenConnections = 64
        }.ToSettings();

        // 2. НАСТРОЙКИ ТОРРЕНТА (Локальные для каждой закачки)
        _torrentSettings = new TorrentSettingsBuilder
        {
            AllowDht = true,
            AllowPeerExchange = true, // Обязательно для поиска пиров через магнеты
            MaximumDownloadRate = 0,
            MaximumUploadRate = 0,
            MaximumConnections = 120,
            UploadSlots = 8,
            CreateContainingDirectory = true // Создает папку фильма, чтобы файлы не валялись в куче
        }.ToSettings();

        // 3. ИНИЦИАЛИЗАЦИЯ ДВИЖКА
        // Он сам подхватит DHT, сам найдет кэш и сам всё запустит.
        _engine = new ClientEngine(engineSettings);
        
        Console.WriteLine("Engine created");
        Console.WriteLine($"DhtEndPoint = {_engine.Settings.DhtEndPoint}");
        
        

        // 4. ТАЙМЕР ПРОГРЕССА
        _progressTimer = new Timer(_ => _ = PublishProgressAsync(CancellationToken.None), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }
    

    public event EventHandler<DownloadItem>? DownloadUpdated;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var savedItems = await _downloadStateRepository.GetAsync(cancellationToken);
        foreach (var savedItem in savedItems.Where(item => item.Status != DownloadStatus.Removed))
        {
            _items[savedItem.Id] = savedItem;

            try
            {
                var manager = await AddManagerAsync(savedItem, cancellationToken);
                _managers[savedItem.Id] = manager;
                DownloadUpdated?.Invoke(this, UpdateFromManager(savedItem.Id, manager, savedItem, persist: false));
            }
            catch (Exception ex)
            {
                var failed = savedItem with
                {
                    Status = DownloadStatus.Error,
                    LastError = ex.Message,
                    DownloadSpeedBytesPerSecond = 0
                };
                _items[failed.Id] = failed;
                await _downloadStateRepository.UpsertAsync(failed, cancellationToken);
                DownloadUpdated?.Invoke(this, failed);
            }
        }

        await ProcessQueueAsync(cancellationToken);
    }

    public Task<IReadOnlyList<DownloadItem>> GetDownloadsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var snapshot = _items.Values
            .Where(item => item.Status != DownloadStatus.Removed)
            .OrderByDescending(item => item.AddedAt)
            .ToList();

        return Task.FromResult<IReadOnlyList<DownloadItem>>(snapshot);
    }

    public async Task<DownloadItem> EnqueueAsync(TorrentRelease release, string saveDirectory, CancellationToken cancellationToken)
    {
        var item = await EnqueueMagnetAsync(release.Title, release.MagnetUri, saveDirectory, cancellationToken);
        var updated = item with
        {
            ReleaseId = release.Id,
            SizeBytes = release.SizeBytes,
            Seeders = release.Seeders,
            Peers = release.Peers
        };
        await UpdateAndPersistAsync(updated, cancellationToken);
        return updated;
    }

    public async Task<DownloadItem> EnqueueMagnetAsync(string title, string magnetUri, string saveDirectory, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var normalizedSaveDirectory = _storagePathService.EnsureDirectory(saveDirectory);
            var item = new DownloadItem
            {
                Id = Guid.NewGuid(),
                Title = title,
                MagnetUri = magnetUri,
                SaveDirectory = normalizedSaveDirectory,
                Status = DownloadStatus.Queued,
                AddedAt = DateTimeOffset.UtcNow
            };

            _items[item.Id] = item;
            await _downloadStateRepository.UpsertAsync(item, cancellationToken);

            var manager = await AddManagerAsync(item, cancellationToken);
            _managers[item.Id] = manager;

            var updated = UpdateFromManager(item.Id, manager, item, persist: false) with { Status = DownloadStatus.Queued };
            _items[item.Id] = updated;
            await _downloadStateRepository.UpsertAsync(updated, cancellationToken);
            DownloadUpdated?.Invoke(this, updated);

            await ProcessQueueAsync(cancellationToken);
            return _items[item.Id];
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task PauseAsync(Guid downloadId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_managers.TryGetValue(downloadId, out var manager))
            await manager.PauseAsync();

        if (_items.TryGetValue(downloadId, out var item))
            await UpdateAndPersistAsync(item with { Status = DownloadStatus.Paused, DownloadSpeedBytesPerSecond = 0 }, cancellationToken);

        await ProcessQueueAsync(cancellationToken);
    }

    public async Task ResumeAsync(Guid downloadId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_items.TryGetValue(downloadId, out var item))
        {
            var updated = item with { Status = DownloadStatus.Queued, LastError = null };
            await UpdateAndPersistAsync(updated, cancellationToken);
        }

        await ProcessQueueAsync(cancellationToken);
    }

    public async Task RemoveAsync(Guid downloadId, bool deleteData, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        TorrentManager? manager = null;
        if (_managers.TryRemove(downloadId, out manager))
            await manager.StopAsync();

        if (_items.TryRemove(downloadId, out var item))
        {
            await _downloadStateRepository.RemoveAsync(downloadId, cancellationToken);
            DownloadUpdated?.Invoke(this, item with { Status = DownloadStatus.Removed, DownloadSpeedBytesPerSecond = 0 });
        }

        if (deleteData && manager is not null)
            DeleteDownloadedData(manager);

        await ProcessQueueAsync(cancellationToken);
    }

    private async Task ProcessQueueAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("PROCESS QUEUE ENTERED");
        var settings = await _settingsRepository.GetAsync(cancellationToken);
        var maxConcurrent = settings.MaxConcurrentDownloads <= 0 ? int.MaxValue : settings.MaxConcurrentDownloads;

        var activeCount = _items.Values.Count(item =>
            item.Status is DownloadStatus.Downloading && _managers.ContainsKey(item.Id));

        Console.WriteLine($"Items: {_items.Count}");
        Console.WriteLine($"Active={activeCount}, Max={maxConcurrent}");

        // ВАЖНО: Фильтруем только те, что стоят в очереди!
        foreach (var item in _items.Values.Where(i => i.Status == DownloadStatus.Queued).OrderBy(i => i.AddedAt))
        {
            if (activeCount >= maxConcurrent)
                break;

            if (!_managers.TryGetValue(item.Id, out var manager))
                continue;
            
            try
            {
                // ВАЖНО: Стартуем торрент ТОЛЬКО если он реально остановлен.
                if (manager.State == TorrentState.Stopped)
                {
                    Console.WriteLine($"Tiers BEFORE = {manager.TrackerManager.Tiers.Count}");
                    await manager.StartAsync();
                    Console.WriteLine($"Tiers AFTER = {manager.TrackerManager.Tiers.Count}");

foreach (var tier in manager.TrackerManager.Tiers)
{
    Console.WriteLine("---- TIER ----");

    foreach (var tracker in tier.Trackers)
        Console.WriteLine(tracker.Uri);
}
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"START ERROR: {ex}");
            }
            
            var updated = UpdateFromManager(item.Id, manager, item, persist: false) with { Status = DownloadStatus.Downloading };
            await UpdateAndPersistAsync(updated, cancellationToken);
            activeCount++;
        }
    }

    private async Task<TorrentManager> AddManagerAsync(DownloadItem item, CancellationToken cancellationToken)
{
    cancellationToken.ThrowIfCancellationRequested();

    const string rawTrackers = """
                               udp://tracker.coppersurfer.tk:6969/announce
                               udp://tracker.openbittorrent.com:6969/announce
                               udp://tracker.opentrackr.org:1337/announce
                               udp://tracker.torrent.eu.org:451/announce
                               udp://tracker.tiny-vps.com:6969/announce
                               udp://open.stealth.si:80/announce
                               udp://exodus.desync.com:6969/announce
                               udp://tracker.cyberia.is:6969/announce
                               udp://tracker.moeking.me:6969/announce
                               udp://opentracker.i2p.rocks:6969/announce
                               udp://explodie.org:6969/announce
                               http://tracker.openbittorrent.com:80/announce
                               https://tracker.nanoha.org:443/announce
                               udp://tracker.dler.org:6969/announce
                               udp://ipv4.tracker.harry.lu:80/announce
                               udp://vibe.rip:6969/announce
                               udp://p4p.arenabg.com:1337/announce
                               udp://tech.ox.ac.uk:6969/announce
                               udp://share.camoe.cn:8080/announce
                               udp://tracker.the688.xyz:6969/announce
                               udp://tracker.kamigami.org:2710/announce
                               udp://bwh.onelg.com:6969/announce
                               udp://tracker.srv00.com:6969/announce
                               """;

    var magnet = MagnetLink.Parse(item.MagnetUri);

    var existingManager = _engine.Torrents.FirstOrDefault(m => m.InfoHashes == magnet.InfoHashes);
    if (existingManager != null)
    {
        Console.WriteLine($"[DEBUG] Менеджер для '{item.Title}' уже есть в движке.");
        return existingManager;
    }

    TorrentManager manager;
    try
    {
        manager = await _engine.AddAsync(magnet, item.SaveDirectory, _torrentSettings);
    }
    catch (Exception ex) when (ex.Message.Contains("already been register", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("[DEBUG] Перехватили параллельный вызов в catch.");
        return _engine.Torrents.First(m => m.InfoHashes == magnet.InfoHashes);
    }

    var publicTrackers = rawTrackers
        .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries)
        .Select(t => t.Trim())
        .ToArray();

    var existingUrls = manager.TrackerManager.Tiers
        .SelectMany(tier => tier.Trackers)
        .Select(t => t.Uri.OriginalString)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    var newTrackers = new List<Uri>();
    foreach (var tracker in publicTrackers)
    {
        if (!existingUrls.Contains(tracker) && Uri.TryCreate(tracker, UriKind.Absolute, out var trackerUri))
        {
            newTrackers.Add(trackerUri);
        }
    }

    if (newTrackers.Count > 0)
    {
        foreach (var trackerUri in newTrackers)
        {
            await manager.TrackerManager.AddTrackerAsync(trackerUri);
        }
        Console.WriteLine($"[DEBUG] Успешно добавлено {newTrackers.Count} дополнительных трекеров.");
    }
    else
    {
        Console.WriteLine("[DEBUG] Новых трекеров для добавления нет.");
    }

    return manager;
}



    private async Task PublishProgressAsync(CancellationToken cancellationToken)
    {
        foreach (var pair in _managers)
        {
            if (!_items.TryGetValue(pair.Key, out var item))
                continue;

            if (item.Status is DownloadStatus.Paused or DownloadStatus.Removed)
                continue;
            
            Console.WriteLine(
                $"[{item.Title}] " +
                $"State={pair.Value.State} | " +
                $"Peers={pair.Value.Peers.Available} | " +
                $"Seeds={pair.Value.Peers.Seeds} | " +
                $"Rate={pair.Value.Monitor.DownloadRate} | " +
                $"Progress={pair.Value.Progress}"
            );

            var updated = UpdateFromManager(pair.Key, pair.Value, item, persist: false);
            _items[pair.Key] = updated;
            await _downloadStateRepository.UpsertAsync(updated, cancellationToken);
            DownloadUpdated?.Invoke(this, updated);

            if (updated.Status == DownloadStatus.Completed && item.Status != DownloadStatus.Completed)
            {
                
                await _historyRepository.AddAsync(new DownloadHistoryItem
                {
                    Title = updated.Title,
                    MagnetUri = updated.MagnetUri,
                    SavePath = updated.SaveDirectory,
                    SizeBytes = updated.SizeBytes,
                    CompletedAt = DateTimeOffset.UtcNow
                }, cancellationToken);

                await ProcessQueueAsync(cancellationToken);
            }
        }
    }

    private DownloadItem UpdateFromManager(Guid id, TorrentManager manager, DownloadItem item, bool persist)
    {
        var speed = manager.Monitor.DownloadRate;
        var size = manager.Torrent?.Size ?? item.SizeBytes;
        var progress = Math.Clamp(manager.Progress, 0, 100);
        var remainingBytes = Math.Max(0, size - (long)(size * (progress / 100d)));
        var eta = speed > 0 && remainingBytes > 0
            ? TimeSpan.FromSeconds(Math.Min(remainingBytes / Math.Max(1, speed), int.MaxValue))
            : (TimeSpan?)null;

        var mappedStatus = MapStatus(manager, item.Status);
        var updated = item with
        {
            Id = id,
            SizeBytes = size,
            Progress = progress,
            DownloadSpeedBytesPerSecond = mappedStatus == DownloadStatus.Paused ? 0 : speed,
            Seeders = manager.Peers.Seeds,
            Peers = manager.Peers.Available,
            Eta = eta,
            Status = mappedStatus,
            CompletedAt = mappedStatus == DownloadStatus.Completed ? item.CompletedAt ?? DateTimeOffset.UtcNow : item.CompletedAt,
            LastError = manager.State == TorrentState.Error ? "Torrent engine reported an error." : item.LastError
        };

        if (persist)
            _items[id] = updated;

        return updated;
    }

    private static DownloadStatus MapStatus(TorrentManager manager, DownloadStatus currentStatus)
    {
        if (currentStatus == DownloadStatus.Paused)
            return DownloadStatus.Paused;

        if (currentStatus == DownloadStatus.Queued && manager.State is TorrentState.Stopped)
            return DownloadStatus.Queued;

        if (manager.Complete || manager.State == TorrentState.Seeding)
            return DownloadStatus.Completed;

        return manager.State switch
        {
            TorrentState.Downloading or TorrentState.Metadata or TorrentState.Hashing or TorrentState.Starting => DownloadStatus.Downloading,
            TorrentState.Paused or TorrentState.HashingPaused => DownloadStatus.Paused,
            TorrentState.Error => DownloadStatus.Error,
            _ => currentStatus
        };
    }

    private async Task UpdateAndPersistAsync(DownloadItem item, CancellationToken cancellationToken)
    {
        _items[item.Id] = item;
        await _downloadStateRepository.UpsertAsync(item, cancellationToken);
        DownloadUpdated?.Invoke(this, item);
    }

    private void DeleteDownloadedData(TorrentManager manager)
    {
        if (manager?.Files == null) return;

        // Шаг 1: Удаляем только файлы, которые принадлежат этому торренту
        foreach (var file in manager.Files)
        {
            if (File.Exists(file.FullPath))
            {
                try
                {
                    File.Delete(file.FullPath);
                }
                catch (Exception ex)
                {
                    System.Console.WriteLine($"[WARN] Не удалось удалить файл {file.FullPath}: {ex.Message}");
                }
            }
        }

        // Шаг 2: Если торрент лежал в собственной подпапке, пробуем удалить её, если она опустела
        // Но проверяем, чтобы это точно был не корень диска!
        var sampleFile = manager.Files.FirstOrDefault();
        if (sampleFile != null)
        {
            var torrentFolder = Path.GetDirectoryName(sampleFile.FullPath);
        
            // Проверяем, что папка существует, это не корень (типа D:\) и она пустая
            if (!string.IsNullOrEmpty(torrentFolder) && 
                Directory.Exists(torrentFolder) && 
                Path.GetPathRoot(torrentFolder) != torrentFolder)
            {
                // Проверяем, остались ли там файлы. Если пусто — сносим подпапку фильма
                if (!Directory.EnumerateFileSystemEntries(torrentFolder).Any())
                {
                    try
                    {
                        Directory.Delete(torrentFolder, recursive: false);
                    }
                    catch { /* ignore */ }
                }
            }
        }
    }

    public void Dispose()
    {
        _progressTimer.Dispose();
        _gate.Dispose();
        _engine.Dispose();
    }
}
