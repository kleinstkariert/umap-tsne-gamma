using System.Reflection;

var coreDll = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
    ".nuget", "packages", "vl.core", "2025.7.2", "lib", "net8.0", "VL.Core.dll");

var asm = Assembly.LoadFrom(coreDll);
foreach (var type in asm.GetTypes().Where(t => t.Name.Contains("Path", StringComparison.OrdinalIgnoreCase)))
    Console.WriteLine(type.FullName);
