using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.NestedCollections;

public sealed class CollectionHierarchy(ILibraryManager library)
{
    // Serialize dashboard mutations so simultaneous requests cannot introduce a cycle.
    public SemaphoreSlim EditLock { get; } = new(1, 1);

    public BoxSet[] GetCollections(User? user = null)
    {
        return library.GetItemList(new InternalItemsQuery(user)
        {
            IncludeItemTypes = [BaseItemKind.BoxSet],
            DtoOptions = DtoOptions.StoredColumnsOnly
        }).OfType<BoxSet>().ToArray();
    }

    public static Dictionary<Guid, Guid[]> GetLinks(IEnumerable<BoxSet> collections)
    {
        var byId = collections.ToDictionary(collection => collection.Id);
        return byId.Values.ToDictionary(
            collection => collection.Id,
            collection => collection.LinkedChildren
                .Where(link => link.ItemId is Guid id && byId.ContainsKey(id))
                .Select(link => link.ItemId!.Value)
                .Distinct()
                .ToArray());
    }

    public static bool CanReach(IReadOnlyDictionary<Guid, Guid[]> links, Guid start, Guid target)
    {
        var visited = new HashSet<Guid>();
        var pending = new Stack<Guid>();
        pending.Push(start);
        while (pending.TryPop(out var current))
        {
            if (current == target)
            {
                return true;
            }

            if (visited.Add(current) && links.TryGetValue(current, out var children))
            {
                foreach (var child in children)
                {
                    pending.Push(child);
                }
            }
        }

        return false;
    }
}
