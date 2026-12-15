using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;

namespace HitlSendReply.Modules.Replies.ArchitectureTests.Layers;

/// <summary>
/// Application holds use cases and little else, as in Evently and Milan's template: each use case in
/// its own folder under its aggregate (Runs/GetRun), ports in Abstractions/&lt;Area&gt;, and the few
/// application services in Services. Nothing loose at the root of an aggregate folder.
/// </summary>
public class ApplicationTests
{
    private static readonly Assembly Application = Replies.Application.AssemblyReference.Assembly;

    private const string Root = "HitlSendReply.Modules.Replies.Application";

    [Fact]
    public void Every_type_sits_in_a_use_case_folder_in_Abstractions_or_in_Services()
    {
        var strays = Application.GetTypes()
            .Where(type => !type.IsNested && type.GetCustomAttribute<CompilerGeneratedAttribute>() is null)
            .Where(type => type.Name != "AssemblyReference")
            .Where(type => !IsPlaced(type.Namespace ?? string.Empty))
            .Select(type => type.FullName)
            .ToList();

        Assert.True(strays.Count == 0, $"Loose in Application: {string.Join(", ", strays)}");
    }

    private static bool IsPlaced(string ns)
    {
        if (!ns.StartsWith(Root + ".", StringComparison.Ordinal))
        {
            return false;
        }

        var segments = ns[(Root.Length + 1)..].Split('.');
        return segments switch
        {
            ["Services"] => true,
            ["Abstractions", _] => true,
            [var aggregate, _] => aggregate is not ("Abstractions" or "Services"),
            _ => false,
        };
    }
}
