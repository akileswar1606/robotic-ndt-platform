using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace RoboticNdt.Desktop;

/// <summary>
/// Late-bound ABB PC SDK adapter. The desktop project can compile without
/// redistributing ABB assemblies; at runtime it loads the locally installed
/// PC SDK selected by the operator.
/// </summary>
public sealed class AbbPcSdkConnector : IDisposable
{
    private AssemblyLoadContext? _loadContext;
    private Assembly? _pcAssembly;
    private object? _controller;
    private object? _scanner;
    private string? _sdkFolder;

    public bool IsConnected => _controller is not null;

    public IReadOnlyList<DiscoveredController> Discover(string sdkFolder)
    {
        LoadSdk(sdkFolder);

        var scannerType = FindType("ABB.Robotics.Controllers.Discovery.NetworkScanner");
        _scanner = Activator.CreateInstance(scannerType)
            ?? throw new InvalidOperationException("Could not create ABB NetworkScanner.");

        InvokeRequired(_scanner, "Scan");
        var controllers = GetProperty(_scanner, "Controllers") as System.Collections.IEnumerable
            ?? throw new InvalidOperationException("PC SDK did not return a controller collection.");

        var found = new List<DiscoveredController>();
        foreach (var item in controllers)
        {
            if (item is null) continue;
            var ip = GetProperty(item, "IPAddress")?.ToString() ?? "";
            var name = GetProperty(item, "ControllerName")?.ToString() ?? GetProperty(item, "Name")?.ToString() ?? "ABB Controller";
            var availability = GetProperty(item, "Availability")?.ToString() ?? "Unknown";
            found.Add(new DiscoveredController(name, ip, availability, item));
        }

        return found;
    }

    public void Connect(string sdkFolder, string ipAddress)
    {
        if (IsConnected) throw new InvalidOperationException("A controller is already connected.");
        LoadSdk(sdkFolder);

        var matches = Discover(sdkFolder);
        var selected = matches.FirstOrDefault(x =>
            string.Equals(x.IpAddress, ipAddress, StringComparison.OrdinalIgnoreCase));

        if (selected is null)
            throw new InvalidOperationException(
                $"No ABB controller with IP '{ipAddress}' was discovered. Check the IP, network and Virtual Controller state.");

        var controllerType = FindType("ABB.Robotics.Controllers.Controller");
        var connectionType = FindType("ABB.Robotics.Controllers.ConnectionType");
        var standalone = Enum.Parse(connectionType, "Standalone");

        // PC SDK 2026 documents Connect(ControllerInfo, ConnectionType, bool).
        var connectMethod = controllerType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(m =>
            {
                var parameters = m.GetParameters();
                return m.Name == "Connect" &&
                       parameters.Length == 3 &&
                       parameters[0].ParameterType.IsInstanceOfType(selected.NativeInfo) &&
                       parameters[1].ParameterType == connectionType &&
                       parameters[2].ParameterType == typeof(bool);
            })
            ?? throw new MissingMethodException(
                "Could not find Controller.Connect(ControllerInfo, ConnectionType, bool).");

        _controller = connectMethod.Invoke(null, new object[] { selected.NativeInfo, standalone, false })
            ?? throw new InvalidOperationException("ABB PC SDK returned a null controller.");

        try
        {
            var userInfoType = FindType("ABB.Robotics.Controllers.UserInfo");
            var defaultUser = userInfoType.GetProperty("DefaultUser", BindingFlags.Public | BindingFlags.Static)?.GetValue(null)
                ?? throw new MissingMemberException("PC SDK UserInfo.DefaultUser was not found.");
            InvokeRequired(_controller, "Logon", defaultUser);
        }
        catch
        {
            SafeDisconnect();
            throw;
        }
    }

    public ControllerSnapshot ReadSnapshot()
    {
        if (_controller is null) throw new InvalidOperationException("Not connected.");
        var name = GetProperty(_controller, "Name")?.ToString() ?? "ABB Controller";
        var state = GetProperty(_controller, "State")?.ToString() ?? "Unknown";
        var mode = GetProperty(_controller, "OperatingMode")?.ToString() ?? "Unknown";
        return new ControllerSnapshot(name, state, mode);
    }

    public void Disconnect()
    {
        if (_controller is null) return;
        try { InvokeIfPresent(_controller, "Logoff"); }
        finally { SafeDisconnect(); }
    }

    private void LoadSdk(string folder)
    {
        if (_pcAssembly is not null && string.Equals(_sdkFolder, folder, StringComparison.OrdinalIgnoreCase))
            return;

        if (!Directory.Exists(folder))
            throw new DirectoryNotFoundException($"PC SDK folder not found: {folder}");

        // Use the target-framework-specific assemblies when available. The SDK root
        // may contain a different build from the .NET 10 assemblies.
        var net10Folder = Path.Combine(folder, "net10.0");
        var assemblyFolder = Directory.Exists(net10Folder) ? net10Folder : folder;
        var pcDll = Path.Combine(assemblyFolder, "ABB.Robotics.Controllers.PC.dll");
        if (!File.Exists(pcDll))
            throw new FileNotFoundException(
                "ABB.Robotics.Controllers.PC.dll was not found in the SDK root or net10.0 folder.", pcDll);

        SafeDisconnect();
        _loadContext = new AssemblyLoadContext("ABB.PC.SDK." + Guid.NewGuid(), isCollectible: true);
        _loadContext.Resolving += ResolveSdkDependency;
        _sdkFolder = assemblyFolder;
        _pcAssembly = _loadContext.LoadFromAssemblyPath(pcDll);
    }

    private Assembly? ResolveSdkDependency(AssemblyLoadContext context, AssemblyName name)
    {
        if (_sdkFolder is null || string.IsNullOrWhiteSpace(name.Name)) return null;
        var candidate = Path.Combine(_sdkFolder, name.Name + ".dll");
        return File.Exists(candidate) ? context.LoadFromAssemblyPath(candidate) : null;
    }

    private Type FindType(string fullName)
    {
        var type = _pcAssembly?.GetType(fullName, throwOnError: false);
        if (type is not null) return type;

        foreach (var file in Directory.EnumerateFiles(_sdkFolder!, "*.dll"))
        {
            try
            {
                var assembly = _loadContext!.LoadFromAssemblyPath(file);
                type = assembly.GetType(fullName, throwOnError: false);
                if (type is not null) return type;
            }
            catch { /* Ignore non-managed or incompatible SDK-side assemblies. */ }
        }

        throw new TypeLoadException($"ABB PC SDK type '{fullName}' was not found. Check the installed SDK version.");
    }

    private static object? GetProperty(object target, string name) =>
        target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance)?.GetValue(target);

    private static void InvokeRequired(object target, string name, params object[] args)
    {
        var method = FindCompatibleMethod(target.GetType(), name, args)
            ?? throw new MissingMethodException(target.GetType().FullName, name);
        method.Invoke(target, args);
    }

    private static void InvokeIfPresent(object target, string name)
    {
        var method = target.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.Instance,
            binder: null, types: Type.EmptyTypes, modifiers: null);
        method?.Invoke(target, null);
    }

    private static MethodInfo? FindCompatibleMethod(Type type, string name, object[] args) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(m => m.Name == name &&
                m.GetParameters().Length == args.Length &&
                m.GetParameters().Select((p, i) =>
                    args[i] is null || p.ParameterType.IsInstanceOfType(args[i])).All(x => x));

    private void SafeDisconnect()
    {
        if (_controller is not null)
        {
            try { InvokeIfPresent(_controller, "Disconnect"); } catch { }
            _controller = null;
        }
    }

    public void Dispose()
    {
        try { Disconnect(); } catch { }
        _scanner = null;
        _pcAssembly = null;
        _loadContext?.Unload();
        _loadContext = null;
    }
}

public sealed record DiscoveredController(string Name, string IpAddress, string Availability, object NativeInfo);
public sealed record ControllerSnapshot(string Name, string State, string OperatingMode);
