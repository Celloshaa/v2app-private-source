namespace ServiceLib.Manager;

internal static class DurableStateFile
{
    public static void WriteAllTextAtomic(string path, string content)
        => WriteAllTextAtomic(path, content, null);

    internal static void WriteAllTextAtomic(string path, string content, Action<string>? beforeReplace)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(content);

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException("Durable state path has no parent directory.");
        Directory.CreateDirectory(directory);

        var tempPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        var backupPath = fullPath + ".bak";
        try
        {
            using (var stream = new FileStream(
                       tempPath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       16 * 1024,
                       FileOptions.WriteThrough))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
            {
                writer.Write(content);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            beforeReplace?.Invoke(tempPath);

            if (File.Exists(fullPath))
            {
                // Same-directory File.Replace keeps the old complete version as .bak and swaps the
                // fully flushed temp file into place as one filesystem replacement operation.
                File.Replace(tempPath, fullPath, backupPath, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(tempPath, fullPath);
            }
        }
        finally
        {
            try
            {
                File.Delete(tempPath);
            }
            catch
            {
            }
        }
    }

    public static string? PreserveCorruptCopy(string path)
    {
        try
        {
            var fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
            {
                return null;
            }

            var directory = Path.GetDirectoryName(fullPath)!;
            var stem = Path.GetFileName(fullPath);
            var corruptPath = Path.Combine(
                directory,
                $"{stem}.corrupt-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.bak");
            File.Copy(fullPath, corruptPath, overwrite: false);
            return corruptPath;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Preserve corrupt durable state", ex);
            return null;
        }
    }
}
