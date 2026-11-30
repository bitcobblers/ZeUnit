using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ZeUnit.CodeView
{
    
    public class IndexValues : List<(string Name, int Index, int Location, Match Match)>
    {
        public IndexValues(Regex match, string code, string defaultValue = null)
        {
            var matches = match.Matches(code);
            this.AddRange(matches.Any()
                ? matches.Select((n, i) => (n.Groups[1].Value, i, n.Groups[1].Index, n)).ToArray()
                : defaultValue != null
                    ? new (string, int, int, Match)[] { (defaultValue, 0, 0, null!) }
                    : Array.Empty<(string, int, int, Match)>());
        }
        public int GetLastIndex((string, int, int Location, Match) lookup)
        {
            return this.Aggregate(0, (value, item) => item.Location < lookup.Location ? item.Index + 1 : value);
        }
        public string GetLast((string, int, int Location, Match) lookup) 
        { 
            for (var i = Count - 1; i >= 0; i--)
            {
                if (this[i].Location < lookup.Location)
                {
                    return this[i].Name;
                }
            }

            return string.Empty;
        }
    }

    public class ZeCodeSolutionProvider : IDisposable
    {
        private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
        {
            "bin",
            "obj",
            ".git",
            "node_modules",
            ".vs",
            ".idea",
            "TestResults",
            "Artifacts"
        };

        private readonly string? solutionDirectory;

        public ZeCodeSolutionProvider(string? startDirectory = null)
        {
            var dir = new DirectoryInfo(startDirectory ?? Environment.CurrentDirectory);

            while (dir != null)
            {
                var slnPath = Directory.EnumerateFiles(dir.FullName, "*.sln").FirstOrDefault();
                if (slnPath != null)
                {
                    solutionDirectory = Path.GetDirectoryName(slnPath);
                    Provider = new PhysicalFileProvider(solutionDirectory!);
                    return;
                }

                dir = dir.Parent;
            }

            Provider = new NullFileProvider();
        }

        public IFileProvider Provider { get; }

        public ICollection<IFileInfo> Code()
        {
            var files = new List<IFileInfo>();
            if (solutionDirectory == null)
            {
                return files;
            }

            GetFiles(string.Empty, files);
            return files;
        }

        private void GetFiles(string subpath, ICollection<IFileInfo> files)
        {
            var contents = Provider.GetDirectoryContents(subpath);
            foreach (var content in contents)
            {
                if (content.IsDirectory)
                {
                    if (IgnoredDirectories.Contains(content.Name))
                    {
                        continue;
                    }

                    var nextSubpath = string.IsNullOrEmpty(subpath) ? content.Name : $"{subpath}/{content.Name}";
                    GetFiles(nextSubpath, files);
                }
                else if (content.Name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    files.Add(content);
                }
            }
        }

        public void Dispose()
        {
            if (Provider is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }

    public class FileIndexParser
    {
        private string defaultNamespace = "test";
        private string defaultClass = "Program";

        private static readonly Regex namespaceRegex = new(@"namespace (.*)[;?]", RegexOptions.Compiled);
        private static readonly Regex classRegex = new(@" class (\w*)", RegexOptions.Compiled);
        private static readonly Regex factRegex = new(@"public (.*[<?]Fact[>?]|Fact) (.*)\((.*)\)", RegexOptions.Compiled);

        public IEnumerable<MethodCodeInfo> ReadTest(IFileInfo sourceCode)
        {
            using var reader = new StreamReader(sourceCode.CreateReadStream(), Encoding.UTF8);
            var code = reader.ReadToEnd();
            if (!code.Contains("Fact", StringComparison.Ordinal))
            {
                yield break;
            }

            var methods = new IndexValues(factRegex, code);
            if (methods.Count == 0)
            {
                yield break;
            }

            var lineBreaks = CollectNewlineOffsets(code);
            var namespaces = new IndexValues(namespaceRegex, code, defaultNamespace);
            var classes = new IndexValues(classRegex, code, defaultClass);

            foreach (var method in methods)
            {
                var currentNameSpace = namespaces.GetLast(method);
                var currentClass = classes.GetLast(method);
                var breakIdx = Array.BinarySearch(lineBreaks, method.Location);
                var line = (breakIdx >= 0 ? breakIdx : ~breakIdx) + 1;
                var methodName = method.Match.Groups[2].Value;
                var methodLifetype = method.Match.Groups[1].Value;
                var methodRequires = (method.Match.Groups[3].Value ?? "").Split(",").Select(n => n.Trim()).ToArray();

                yield return new MethodCodeInfo(
                    sourceCode.PhysicalPath!,
                    line,
                    currentNameSpace,
                    currentClass,
                    methodName,
                    methodLifetype,
                    methodRequires);
            }
        }

        private static int[] CollectNewlineOffsets(string code)
        {
            var offsets = new List<int>(64);
            var idx = code.IndexOf('\n');
            while (idx >= 0)
            {
                offsets.Add(idx);
                idx = code.IndexOf('\n', idx + 1);
            }

            return offsets.ToArray();
        }
    }
}
