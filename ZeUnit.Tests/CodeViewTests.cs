using ZeUnit.Assertions;
using ZeUnit.CodeView;

namespace ZeUnit.Tests;

public class CodeViewTests
{
    public Fact ReturnsEmptyWhenNoSolutionExistsInAncestors()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"zeunit-nosln-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            using var provider = new ZeCodeSolutionProvider(tempDir);
            var files = provider.Code();

            return (files.Count == 0, $"Expected 0 files when no .sln exists, got {files.Count}");
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    public Fact ExcludesBinAndObjDirectoriesWhenScanningSolution()
    {
        using var provider = new ZeCodeSolutionProvider();
        var files = provider.Code();

        var hasAnySource = files.Count > 0;
        var hasIgnoredDir = files.Any(f =>
            f.PhysicalPath != null
            && (f.PhysicalPath.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || f.PhysicalPath.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)));

        return (hasAnySource && !hasIgnoredDir,
            $"hasAnySource={hasAnySource}, hasIgnoredDir={hasIgnoredDir}");
    }
}
