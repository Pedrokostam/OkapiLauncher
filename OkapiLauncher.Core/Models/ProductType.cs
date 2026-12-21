using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OkapiLauncher.Core.Exceptions;

namespace OkapiLauncher.Core.Models;

[Flags]
public enum AvType
{
    None = 0,
    Professional = 1,
    Runtime = 2,
    Library = 4,
    DeepLearning = 8,
    CPU = 16,
    GPU = 32,
    DeepLearningGPU = DeepLearning + GPU,
    DeepLearningCPU = DeepLearning + CPU,
    NonVersionableTypes = Runtime | DeepLearning | Library
}
public class ProductType : IComparable<ProductType>, IComparable
{
    public static readonly ProductType Professional = new("Professional", AvType.Professional);
    public static readonly ProductType Runtime = new("Runtime", AvType.Runtime);
    public static readonly ProductType DeepLearningGPU = new("DeepLearning GPU", AvType.DeepLearningGPU);
    public static readonly ProductType DeepLearningCPU = new("DeepLearning CPU", AvType.DeepLearningCPU);
    public static readonly ProductType AnyDeepLearning = new("DeepLearning", AvType.DeepLearning);
    public static readonly ProductType Library = new("Library", AvType.Library);
    public string Name { get; }
    private readonly List<ProductType> _supportedAvTypes = [];
    public AvType Type { get; }
    public IReadOnlyCollection<ProductType> SupportedAvTypes => _supportedAvTypes.AsReadOnly();

    public static ProductType FromAvType(AvType type)
    {
        return type switch
        {
            AvType.Professional => Professional,
            AvType.Runtime => Runtime,
            AvType.Library => Library,
            AvType.DeepLearningGPU => DeepLearningGPU,
            AvType.DeepLearningCPU => DeepLearningCPU,
            AvType.DeepLearning => AnyDeepLearning,
            _ => throw new NotSupportedException()
        };
    }

    private ProductType(string name, AvType type)
    {
        Name = name;
        Type = type;
    }

    /// <summary>
    /// Finds the path to the root folder.
    /// </summary>
    /// <param name="filepath">Path to the executable file of this type</param>
    /// <returns>Path to the root folder accoring to the filepath and type</returns>
    public string GetRootFolder(string filepath)
    {
        // the same thing tat is calculated in PathStem, but larger by 1
        // Can possibly avoid code duplication?
        int steps = this.Type switch
        {
            AvType.Professional => 1,
            AvType.Runtime => 1,
            AvType.DeepLearningGPU or AvType.DeepLearningCPU => 3,
            AvType.Library => 3,
            _ => throw new NotSupportedException(),
        };
        string[] dots = new string[steps];
        Array.Fill(dots, "..");
        string ladder = string.Join(Path.DirectorySeparatorChar, dots);
        return Path.GetFullPath(Path.Combine(filepath, ladder));
    }

    static ProductType()
    {
        Professional._supportedAvTypes.Add(Professional);

        Runtime._supportedAvTypes.Add(Runtime);
        Runtime._supportedAvTypes.Add(Professional);

        DeepLearningGPU._supportedAvTypes.Add(AnyDeepLearning);
        DeepLearningGPU._supportedAvTypes.Add(DeepLearningGPU);
        DeepLearningGPU._supportedAvTypes.Add(DeepLearningCPU);

        DeepLearningCPU._supportedAvTypes.Add(AnyDeepLearning);
        DeepLearningCPU._supportedAvTypes.Add(DeepLearningGPU);
        DeepLearningCPU._supportedAvTypes.Add(DeepLearningCPU);

        AnyDeepLearning._supportedAvTypes.Add(AnyDeepLearning);
        AnyDeepLearning._supportedAvTypes.Add(DeepLearningGPU);
        AnyDeepLearning._supportedAvTypes.Add(DeepLearningCPU);

        Library._supportedAvTypes.Add(Library);
    }

    public bool SupportsType(ProductType type)
    {
        return _supportedAvTypes.Contains(type);
    }

    public int CompareTo(ProductType? other)
    {
        if (other is null)
        {
            return 1;
        }
        return Type.CompareTo(other.Type);
    }
    public override string ToString() => Name;
    /// <summary>
    /// Find matching <see cref="AvType"/> based on the filename.
    /// </summary>
    /// <param name="filepath">Path to a file, or its name.</param>
    /// <returns>Matching <see cref="AvType"/></returns>
    /// <exception cref="InvalidAppTypeNameException"></exception>
    public static AvType GetAvTypeFromFilename(string filepath)
    {
        string name = Path.GetFileName(filepath).ToLowerInvariant();
        return name switch
        {
            "adaptivevisionstudio.exe" => AvType.Professional,
            "auroravisionstudio.exe" => AvType.Professional,
            "fabimagestudio.exe" => AvType.Professional,
            //
            "adaptivevisionexecutor.exe" => AvType.Runtime,
            "auroravisionexecutor.exe" => AvType.Runtime,
            "fabimageexecutor.exe" => AvType.Runtime,
            //
            "avl.dll" => AvType.Library,
            "fil.dll" => AvType.Library,
            //
            "deeplearningeditor.exe" => CheckDlType(filepath),
            _ => throw new InvalidAppTypeNameException(name)
        };
    }
    private static AvType CheckDlType(string filepath)
    {
        try
        {
            var root = new FileInfo(filepath).Directory!.Parent!.Parent!.FullName;
            var deps = Path.Join(root, "Deps_x64");
            if (Directory.Exists(deps))
            {
                var cudaPresent = Directory.EnumerateFiles(deps, "cublas*.dll").Any();
                if (cudaPresent)
                {
                    return AvType.DeepLearningGPU;
                }
            }
            var torch = Path.Join(root, "Deps_x64");
            if (Directory.Exists(deps))
            {
                var cudaPresent = Directory.EnumerateFiles(deps, "cublas*.dll").Any();
                if (cudaPresent)
                {
                    return AvType.DeepLearningGPU;
                }
            }
            return AvType.DeepLearningCPU;
        }
        catch (Exception)
        {
            return AvType.DeepLearningCPU;
        }

    }
    /// <summary>
    /// Find matching <see cref="ProductType"/> based on the filename.
    /// </summary>
    /// <returns>Matching <see cref="ProductType"/></returns>
    /// <inheritdoc cref="GetAvTypeFromFilename(string)(string)"/>
    public static ProductType FromFilepath(string filepath) => FromAvType(GetAvTypeFromFilename(filepath));
    public bool IsExecutable => Type != AvType.Library;
    public int CompareTo(object? obj) => CompareTo(obj as ProductType);
    public static implicit operator AvType(ProductType type) => type.Type;

    public bool HasFlag(AvType type)
    {
        return Type.HasFlag(type);
    }
}