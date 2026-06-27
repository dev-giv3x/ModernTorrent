namespace ModernTorrent.App.Services;

public static class Formatters
{
    public static string Size(long bytes)
    {
        if (bytes <= 0)
            return "неизвестно";

        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:0.##} {units[unit]}";
    }

    public static string Speed(long bytesPerSecond)
    {
        return bytesPerSecond <= 0 ? "0 KB/s" : $"{Size(bytesPerSecond)}/s";
    }

    public static string Eta(TimeSpan? eta)
    {
        if (eta is null)
            return "-";

        if (eta.Value.TotalHours >= 1)
            return $"{(int)eta.Value.TotalHours} ч {eta.Value.Minutes} мин";

        return $"{eta.Value.Minutes} мин {eta.Value.Seconds} с";
    }
}
