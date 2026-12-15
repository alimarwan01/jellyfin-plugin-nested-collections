using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller.Plugins;
using MediaBrowser.Model.Plugins;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.NestedCollections;

public sealed class Plugin : BasePlugin, IHasWebPages
{
    public Plugin()
    {
        var assembly = GetType().Assembly;
        SetAttributes(assembly.Location, Path.GetDirectoryName(assembly.Location)!, assembly.GetName().Version!);
    }

    public override string Name => "Nested Collections";

    public override string Description => "Nest Jellyfin collections and keep the main Collections library at the top level.";

    public override Guid Id => new("6f4b7d0d-8294-4f1c-912e-f255936f9631");

    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = nameof(NestedCollections),
            DisplayName = Name,
            EmbeddedResourcePath = $"{GetType().Namespace}.Configuration.html"
        };
    }
}

public sealed class ServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection services, MediaBrowser.Controller.IServerApplicationHost applicationHost)
    {
        services.AddSingleton<CollectionHierarchy>();
        services.AddSingleton<CollectionLayouts>();
        services.AddScoped<CollectionsLibraryFilter>();
        services.Configure<MvcOptions>(options =>
            options.Filters.Add(new ServiceFilterAttribute(typeof(CollectionsLibraryFilter)) { Order = 100 }));
    }
}
