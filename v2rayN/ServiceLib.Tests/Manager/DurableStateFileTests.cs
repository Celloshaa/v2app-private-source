namespace ServiceLib.Tests.Manager;

public class DurableStateFileTests
{
    [Test]
    public async Task AtomicReplace_ProducesNewFileAndCompleteBackup()
    {
        var root = Path.Combine(Path.GetTempPath(), "v2app-durable-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var path = Path.Combine(root, "state.json");
            File.WriteAllText(path, "{\"version\":1}");

            DurableStateFile.WriteAllTextAtomic(path, "{\"version\":2}");

            await File.ReadAllText(path).Should().BeEqualTo("{\"version\":2}");
            await File.ReadAllText(path + ".bak").Should().BeEqualTo("{\"version\":1}");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task FaultBeforeReplace_LeavesOldFileIntactAndNoTempResidue()
    {
        var root = Path.Combine(Path.GetTempPath(), "v2app-durable-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var path = Path.Combine(root, "state.json");
            File.WriteAllText(path, "old-complete");
            var threw = false;
            try
            {
                DurableStateFile.WriteAllTextAtomic(path, "new-complete", _ => throw new IOException("fault injection"));
            }
            catch (IOException)
            {
                threw = true;
            }

            await threw.Should().BeTrue();
            await File.ReadAllText(path).Should().BeEqualTo("old-complete");
            await Directory.GetFiles(root, "*.tmp").Length.Should().BeEqualTo(0);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task PreserveCorruptCopy_KeepsExactBytesForRecovery()
    {
        var root = Path.Combine(Path.GetTempPath(), "v2app-durable-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var path = Path.Combine(root, "state.json");
            var bytes = new byte[] { 0x7b, 0x00, 0xff, 0x7d };
            File.WriteAllBytes(path, bytes);

            var preserved = DurableStateFile.PreserveCorruptCopy(path);

            await preserved.Should().NotBeNull();
            await File.ReadAllBytes(preserved!).Should().BeEquivalentTo(bytes);
            await File.ReadAllBytes(path).Should().BeEquivalentTo(bytes);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
