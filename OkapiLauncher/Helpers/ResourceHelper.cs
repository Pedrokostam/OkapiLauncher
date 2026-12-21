using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using OkapiLauncher.Properties;

namespace OkapiLauncher.Helpers;
public static class ResourceHelper
{
    private static readonly string AssemblyName = typeof(ResourceHelper).Assembly.GetName().Name!;

    private static Uri PackUri(string path) => new($"pack://application:,,,/{AssemblyName};component/{path.TrimStart('/')}", UriKind.Absolute);

    /// <summary>
    /// Retrieves the stream of the given resource.
    /// </summary>
    /// <param name="pathToResource">Path to the resource starting from the root of the project. E.g. <code>Resources/Icons/AppIcon.ico</code></param>
    /// <returns></returns>
    public static Stream GetResourceStream(string pathToResource)
    {
        var stream = Application.GetResourceStream(PackUri(pathToResource))?.Stream;
        return stream is null ? throw new FileNotFoundException(pathToResource) : stream;
    }

    /// <summary>
    /// Retrieves the stream of the given resource.
    /// </summary>
    /// <param name="pathToResource">Path to the resource starting from the root of the project. E.g. <code>Resources/Icons/AppIcon.ico</code></param>
    /// <returns></returns>
    public static bool TryGetResourceStream(string pathToResource, [NotNullWhen(true)] out Stream? stream)
    {
        stream = Application.GetResourceStream(PackUri(pathToResource))?.Stream;
        return stream is not null;
    }

    /// <summary>
    /// Retrieves the icon resource at the given path.
    /// </summary>
    /// <inheritdoc cref="GetResourceStream(string)"/>
    public static Icon? GetIconResource(string pathToResource)
    {
        if (GetResourceStream(pathToResource) is not Stream stream)
        {
            throw new FileNotFoundException(pathToResource);
        }
        return new Icon(stream);
    }

    /// <summary>
    /// Retrieves the icon resource at the given path.
    /// </summary>
    /// <inheritdoc cref="GetResourceStream(string)"/>
    public static bool TryGetIconResource(string pathToResource, [NotNullWhen(true)] out Icon? icon)
    {
        if (!TryGetResourceStream(pathToResource, out Stream? stream))
        {
            icon = default;
            return false;
        }
        icon = new Icon(stream);
        stream.Dispose();
        return true;
    }

    public static string? GetTextResource(string pathToResource)
    {
        return Resources.ResourceManager.GetString(pathToResource, CultureInfo.InvariantCulture);
    }
}