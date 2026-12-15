using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;

namespace HitlSendReply.Modules.Notifications.ArchitectureTests.Layers;

/// <summary>
/// As in Replies: each use case in its own folder under its aggregate (Deliveries/SendDelivery), ports
/// in Abstractions/&lt;Area&gt;, application services in Services. Nothing loose.
/// </summary>
public class ApplicationTests
{
    private const string Root = "HitlSendReply.Modules.Notifications.Application";

    [Fact]
    public void Every_type_sits_in_a_use_case_folder_in_Abstractions_or_in_Services()
    {
        var strays = Notifications.Application.AssemblyReference.Assembly.GetTypes()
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

        return ns[(Root.Length + 1)..].Split('.') switch
        {
            ["Services"] => true,
            ["Abstractions", _] => true,
            [var aggregate, _] => aggregate is not ("Abstractions" or "Services"),
            _ => false,
        };
    }
}
