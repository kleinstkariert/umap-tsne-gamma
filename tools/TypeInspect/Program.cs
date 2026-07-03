var umapAsm = System.Reflection.Assembly.LoadFrom(
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".nuget", "packages", "umap", "1.0.62830", "lib", "net8.0", "UMAP.dll"));

var iface = umapAsm.GetType("UMAP.IProvideRandomValues")!;
foreach (var method in iface.GetMethods())
    Console.WriteLine(method.ToString());
foreach (var prop in iface.GetProperties())
    Console.WriteLine("prop: " + prop);
