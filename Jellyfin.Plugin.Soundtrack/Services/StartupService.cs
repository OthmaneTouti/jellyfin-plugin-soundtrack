using System;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Soundtrack.Helpers;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace Jellyfin.Plugin.Soundtrack.Services;

/// <summary>
/// Startup service that registers the index.html transformation with the File Transformation plugin.
/// </summary>
public class StartupService : IHostedService
{
    private readonly ILogger<StartupService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="StartupService"/> class.
    /// </summary>
    public StartupService(ILogger<StartupService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Soundtrack Finder Startup: Registering file transformations...");

        try
        {
            RegisterIndexHtmlTransformation();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register Soundtrack Finder transformations");
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private void RegisterIndexHtmlTransformation()
    {
        // Find the FileTransformation plugin assembly via reflection
        Assembly? fileTransformAssembly = null;

        foreach (var context in AssemblyLoadContext.All)
        {
            foreach (var assembly in context.Assemblies)
            {
                if (assembly.FullName?.Contains(".FileTransformation", StringComparison.OrdinalIgnoreCase) == true)
                {
                    fileTransformAssembly = assembly;
                    break;
                }
            }

            if (fileTransformAssembly != null) break;
        }

        if (fileTransformAssembly == null)
        {
            _logger.LogWarning("File Transformation plugin not found. Soundtrack Finder script injection will not work. Please install the File Transformation plugin.");
            return;
        }

        // Get the PluginInterface type
        var pluginInterfaceType = fileTransformAssembly.GetType("Jellyfin.Plugin.FileTransformation.PluginInterface");
        if (pluginInterfaceType == null)
        {
            _logger.LogWarning("Could not find PluginInterface type in File Transformation plugin");
            return;
        }

        // Get the RegisterTransformation method
        var registerMethod = pluginInterfaceType.GetMethod("RegisterTransformation", BindingFlags.Static | BindingFlags.Public);
        if (registerMethod == null)
        {
            _logger.LogWarning("Could not find RegisterTransformation method in File Transformation plugin");
            return;
        }

        // Build the registration payload
        var payload = new JObject
        {
            ["id"] = "d4f5e6a7-8b9c-0d1e-2f3a-4b5c6d7e8f90", // Unique ID for our transformation
            ["fileNamePattern"] = "index.html",
            ["callbackAssembly"] = typeof(TransformationPatches).Assembly.FullName,
            ["callbackClass"] = typeof(TransformationPatches).FullName,
            ["callbackMethod"] = "IndexHtml"
        };

        // Invoke registration
        registerMethod.Invoke(null, new object?[] { payload });

        _logger.LogInformation("Successfully registered Soundtrack Finder script injection with File Transformation plugin.");
    }
}
