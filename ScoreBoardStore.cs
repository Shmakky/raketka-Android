using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Raketka;

internal readonly record struct ScoreEntry(string Name, int Points, Guid Id = default);

internal sealed class ScoreBoardStore(string localPath, string? sharedPath = null)
{
    internal const int Size = 10;
    internal const int NameLength = 12;

    internal static ScoreBoardStore CreateDefault()
    {
        string previousPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Raketka", "scores.txt");
        if (OperatingSystem.IsWindows())
            return new ScoreBoardStore(previousPath, @"W:\_\scores.txt");

        if (OperatingSystem.IsAndroid())
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return new ScoreBoardStore(Path.Combine(appData, "scores.txt"), @"W:\_\scores.txt");
        }

        string homePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".Raketka", "scores.txt");
        string localPath = File.Exists(homePath) || !File.Exists(previousPath) ? homePath : previousPath;
        return new ScoreBoardStore(localPath);
    }

    internal static int Rank(List<ScoreEntry> board, int points)
    {
        int rank = board.FindIndex(entry => entry.Points < points);
        return rank < 0 ? board.Count : rank;
    }

    internal static bool IsNameLetter(char character)
    {
        if (character is >= '0' and <= '9')
            return true;
        if (!char.IsLetter(character))
            return false;
        string decomposed = character.ToString().Normalize(NormalizationForm.FormD);
        return decomposed[0] is >= 'A' and <= 'Z';
    }

    internal List<ScoreEntry> Read() => AccessBoard(null);

    internal List<ScoreEntry> Submit(ScoreEntry entry) => AccessBoard(entry);

    private List<ScoreEntry> AccessBoard(ScoreEntry? entry)
    {
        if (sharedPath is not null && File.Exists(sharedPath))
        {
            try
            {
                return AccessBoard(sharedPath, entry, requireExisting: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // W: may disappear or become read-only between reads and writes.
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(localPath))!);
        return AccessBoard(localPath, entry, requireExisting: false);
    }

    private static List<ScoreEntry> AccessBoard(string path, ScoreEntry? entry, bool requireExisting)
    {
        using FileStream gate = OpenGate(path);
        List<ScoreEntry> board = ReadBoard(path, requireExisting);
        if (entry is { } score && !board.Exists(item => item.Id == score.Id) && Insert(board, score))
            WriteBoard(path, board);
        return board;
    }

    private static FileStream OpenGate(string path)
    {
        var waiting = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException exception) when (
                (exception.HResult & 0xFFFF) is 32 or 33 && waiting.Elapsed < TimeSpan.FromSeconds(3))
            {
                Thread.Sleep(Random.Shared.Next(20, 51));
            }
        }
    }

    private static List<ScoreEntry> ReadBoard(string path, bool requireExisting)
    {
        var board = new List<ScoreEntry>(Size);
        FileStream source;
        try
        {
            source = requireExisting
                ? new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read)
                : File.OpenRead(path);
        }
        catch (FileNotFoundException) when (!requireExisting)
        {
            return board;
        }

        using (source)
        using (var reader = new StreamReader(source))
        {
            while (reader.ReadLine() is { } line)
            {
                int separator = line.IndexOf('\t');
                if (separator <= 0 ||
                    !int.TryParse(line.AsSpan(0, separator), NumberStyles.None, CultureInfo.InvariantCulture, out int points))
                    continue;

                ReadOnlySpan<char> nameText = line.AsSpan(separator + 1);
                int idSeparator = nameText.IndexOf('\t');
                Guid id = Guid.Empty;
                if (idSeparator >= 0)
                {
                    Guid.TryParseExact(nameText[(idSeparator + 1)..], "N", out id);
                    nameText = nameText[..idSeparator];
                }

                var name = new StringBuilder(NameLength);
                foreach (char value in nameText.Trim())
                {
                    char character = char.ToUpperInvariant(value);
                    if (character == ' ' || IsNameLetter(character))
                        name.Append(character);
                    if (name.Length == NameLength)
                        break;
                }

                string player = name.ToString().Trim();
                Insert(board, new ScoreEntry(player.Length == 0 ? "HRÁČ" : player, points, id));
            }
        }

        return board;
    }

    private static bool Insert(List<ScoreEntry> board, ScoreEntry entry)
    {
        int rank = Rank(board, entry.Points);
        if (rank >= Size)
            return false;

        board.Insert(rank, entry);
        if (board.Count > Size)
            board.RemoveAt(Size);
        return true;
    }

    private static void WriteBoard(string path, List<ScoreEntry> board)
    {
        string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using (var writer = new StreamWriter(file, new UTF8Encoding(false), leaveOpen: true))
                {
                    foreach (ScoreEntry entry in board)
                    {
                        writer.Write(entry.Points.ToString(CultureInfo.InvariantCulture));
                        writer.Write('\t');
                        writer.Write(entry.Name);
                        if (entry.Id != Guid.Empty)
                        {
                            writer.Write('\t');
                            writer.Write(entry.Id.ToString("N"));
                        }
                        writer.WriteLine();
                    }
                }
                file.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A failed cleanup only leaves an unused temporary file.
            }
        }
    }
}
