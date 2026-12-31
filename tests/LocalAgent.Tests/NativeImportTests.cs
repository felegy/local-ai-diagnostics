using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;
using LocalAgent.Cli;

namespace LocalAgent.Tests;

/// <summary>
/// The ways from local-agent.dll into native code (ADR-0045). The tests read what the compiler wrote, however the sources name
/// it. They do not see what an allowed assembly or a package does inside, or a type that reflection finds by its name.
/// </summary>
public sealed class NativeImportTests : IDisposable
{
    // Library, function, and the type with the import. A new line needs an ADR that amends ADR-0045.
    private static readonly string[] Imports =
    [
        "libc open LocalAgent.Host.NativeFile",
        "libc statx LocalAgent.Host.NativeFile",
    ];

    private const string Interop = "System.Runtime.InteropServices";

    // Everything else in this namespace is refused: NativeLibrary loads a library, and other types turn an address into a
    // function or a function into an address. A list of the allowed types also refuses what a later .NET adds.
    private static readonly string[] AllowedInteropTypes =
    [
        $"{Interop}.ExternalException", // the base type of an exception that the console throws
        $"{Interop}.InAttribute", // the compiler writes it for an "in" parameter
        $"{Interop}.Marshal", // only the members below
        $"{Interop}.SafeHandle", // the base type of SafeFileHandle, which gives the number of the descriptor
    ];

    private static readonly string[] AllowedMarshalMembers = ["GetLastPInvokeError", "InitHandle"];

    // Ways into native code or raw memory outside of that namespace.
    private static readonly string[] RefusedTypes =
    [
        "System.Runtime.CompilerServices.UnsafeAccessorAttribute", // calls private functions of the runtime, also its imports
        "System.Runtime.CompilerServices.UnsafeAccessorTypeAttribute",
        "System.Runtime.CompilerServices.Unsafe", // reads and writes any memory, also without AllowUnsafeBlocks
    ];

    // Load an assembly or a library, or make code at run time.
    private static readonly string[] RefusedNamespaces = ["System.Runtime.Loader", "System.Reflection.Emit"];

    // The compiler puts it on the module when AllowUnsafeBlocks is on, also if no code is unsafe.
    private const string UnsafeMark = "System.Security.UnverifiableCodeAttribute";

    private readonly PEReader _file = new(File.OpenRead(typeof(CommandTable).Assembly.Location));
    private readonly MetadataReader _metadata;

    public NativeImportTests() => _metadata = _file.GetMetadataReader();

    public void Dispose() => _file.Dispose();

    private string NameOf(TypeReference type) =>
        type.ResolutionScope.Kind == HandleKind.TypeReference
            ? $"{NameOf(_metadata.GetTypeReference((TypeReferenceHandle)type.ResolutionScope))}.{_metadata.GetString(type.Name)}"
            : $"{_metadata.GetString(type.Namespace)}.{_metadata.GetString(type.Name)}";

    private List<string> ReferencedTypes()
    {
        var types = _metadata.TypeReferences.Select(t => NameOf(_metadata.GetTypeReference(t))).ToList();
        // Proof that the list is read: every program refers to this type.
        Assert.Contains("System.Object", types);
        return types;
    }

    [Fact]
    public void The_program_imports_only_the_listed_native_functions()
    {
        var found = new List<string>();
        foreach (var method in _metadata.MethodDefinitions.Select(_metadata.GetMethodDefinition))
        {
            if (method.Attributes.HasFlag(MethodAttributes.PinvokeImpl))
            {
                var import = method.GetImport();
                var type = _metadata.GetTypeDefinition(method.GetDeclaringType());
                found.Add($"{_metadata.GetString(_metadata.GetModuleReference(import.Module).Name)} {_metadata.GetString(import.Name)} "
                    + $"{_metadata.GetString(type.Namespace)}.{_metadata.GetString(type.Name)}");
            }
            else
            {
                // A method without code would get it from the runtime. Only an abstract method and the methods of a delegate
                // have none, and the compiler marks the second kind as "runtime".
                Assert.True(
                    method.RelativeVirtualAddress != 0
                        || method.Attributes.HasFlag(MethodAttributes.Abstract)
                        || method.ImplAttributes.HasFlag(MethodImplAttributes.Runtime),
                    $"{_metadata.GetString(method.Name)} has no code");
            }
        }

        Assert.Equal(Imports, found.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_program_uses_no_type_that_leads_to_native_code_another_way()
    {
        var refused = ReferencedTypes().Where(t =>
            (t.StartsWith(Interop + ".", StringComparison.Ordinal) && !AllowedInteropTypes.Contains(t, StringComparer.Ordinal))
            || RefusedTypes.Contains(t, StringComparer.Ordinal)
            || RefusedNamespaces.Any(n => t.StartsWith(n + ".", StringComparison.Ordinal)));

        Assert.Empty(refused);
    }

    [Fact]
    public void The_program_uses_only_the_listed_members_of_Marshal()
    {
        var used = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var member in _metadata.MemberReferences.Select(_metadata.GetMemberReference))
        {
            if (member.Parent.Kind == HandleKind.TypeReference
                && NameOf(_metadata.GetTypeReference((TypeReferenceHandle)member.Parent)) == $"{Interop}.Marshal")
            {
                used.Add(_metadata.GetString(member.Name));
            }
        }

        Assert.Equal(AllowedMarshalMembers, used);
    }

    // The compiled program does not show what the linker adds, so this reads the build files of the repository. It does not see
    // what the SDK, a package or the command line of the build adds.
    [Fact]
    public void The_build_links_no_other_native_code()
    {
        var source = Path.Combine(Repository.Root, "src");
        // bin and obj hold generated files, for example the imports of NuGet.
        var files = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(source, f).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Concat(Directory.EnumerateFiles(Repository.Root))
            .Where(f => Path.GetExtension(f) is ".csproj" or ".props" or ".targets")
            .ToList();
        Assert.Contains(files, f => Path.GetFileName(f) == "LocalAgent.csproj");
        Assert.Contains(files, f => Path.GetFileName(f) == "Directory.Build.props");

        var elements = files.SelectMany(f => XDocument.Load(f).Descendants()).ToList();
        // MSBuild ignores the case of these names.
        bool Is(XElement element, string name) => element.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(elements, e => Is(e, "NativeLibrary") || Is(e, "LinkerArg") || Is(e, "DirectPInvokeList"));
        var bound = Assert.Single(elements, e => Is(e, "DirectPInvoke"));
        Assert.Equal("""<DirectPInvoke Include="libc" />""", bound.ToString());
    }

    [Fact]
    public void The_program_is_compiled_without_unsafe_code() => Assert.DoesNotContain(UnsafeMark, ReferencedTypes());
}
