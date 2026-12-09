using System.Globalization;

namespace Verger.Core.Logging;

/// <summary>Journal des erreurs (NF-10).</summary>
public interface ILog
{
    void Info(string message);
    void Error(string message, Exception? exception = null);
}

/// <summary>Journal texte dans le dossier de l'appli, avec rotation à taille fixe. Ne lève jamais d'exception.</summary>
public sealed class FileLog(string path, long maxBytes = 1_000_000, Func<DateTimeOffset>? clock = null) : ILog
{
    private readonly Lock _gate = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.Now);

    public string FilePath { get; } = path;

    public void Info(string message) => Write("INFO", message, null);

    public void Error(string message, Exception? exception = null) => Write("ERREUR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        try
        {
            lock (_gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length > maxBytes)
                    File.Move(FilePath, FilePath + ".1", overwrite: true);
                var line = $"{_clock().ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture)} [{level}] {message}";
                if (exception is not null) line += Environment.NewLine + exception;
                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
        }
        catch (IOException)
        {
            // Le journal ne doit jamais faire tomber l'appli.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

/// <summary>Journal mémoire, pour les tests et avant l'ouverture du fichier.</summary>
public sealed class MemoryLog : ILog
{
    public List<string> Entries { get; } = [];
    public void Info(string message) => Entries.Add("INFO " + message);
    public void Error(string message, Exception? exception = null) => Entries.Add("ERREUR " + message + (exception is null ? "" : " : " + exception.Message));
}
