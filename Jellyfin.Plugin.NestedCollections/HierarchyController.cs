using MediaBrowser.Common.Api;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.IO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.NestedCollections;

[ApiController]
[Authorize(Policy = Policies.RequiresElevation)]
[Route("NestedCollections")]
public sealed class HierarchyController(ILibraryManager library, ICollectionManager collections, IFileSystem fileSystem,
    CollectionHierarchy hierarchy) : ControllerBase
{

    [HttpGet]
    public CollectionEntry[] Get()
    {
        var entries = hierarchy.GetCollections();
        var links = CollectionHierarchy.GetLinks(entries);
        return entries.OrderBy(collection => collection.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(collection => new CollectionEntry(collection.Id, collection.Name, links[collection.Id]))
            .ToArray();
    }

    [HttpPut("{parentId:guid}/Children/{childId:guid}")]
    public async Task<IActionResult> Link(Guid parentId, Guid childId, CancellationToken cancellationToken)
    {
        await hierarchy.EditLock.WaitAsync(cancellationToken);
        try
        {
            var links = CollectionHierarchy.GetLinks(hierarchy.GetCollections());
            if (!links.TryGetValue(parentId, out var children) || !links.ContainsKey(childId))
            {
                return NotFound("Both collections must exist.");
            }

            if (children.Contains(childId))
            {
                return NoContent();
            }

            if (CollectionHierarchy.CanReach(links, childId, parentId))
            {
                return Conflict("This link would create a collection loop.");
            }

            await collections.AddToCollectionAsync(parentId, [childId]);
            return NoContent();
        }
        finally
        {
            hierarchy.EditLock.Release();
        }
    }

    [HttpDelete("{parentId:guid}/Children/{childId:guid}")]
    public async Task<IActionResult> Unlink(Guid parentId, Guid childId, CancellationToken cancellationToken)
    {
        await hierarchy.EditLock.WaitAsync(cancellationToken);
        try
        {
            if (library.GetItemById(parentId) is not BoxSet parent)
            {
                return NotFound("The parent collection no longer exists.");
            }

            if (parent.LinkedChildren.Any(link => link.ItemId == childId)
                && library.GetItemById(childId) is BoxSet)
            {
                await collections.RemoveFromCollectionAsync(parentId, [childId]);
            }

            return NoContent();
        }
        finally
        {
            hierarchy.EditLock.Release();
        }
    }

    [HttpPost("{parentId:guid}/Groups")]
    public async Task<ActionResult<CollectionEntry>> CreateGroup(Guid parentId, GroupRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 100)
        {
            return BadRequest("Enter a group name between 1 and 100 characters.");
        }

        await hierarchy.EditLock.WaitAsync(cancellationToken);
        try
        {
            if (library.GetItemById(parentId) is not BoxSet parent)
            {
                return NotFound("The parent collection no longer exists.");
            }

            var folder = await collections.GetCollectionsFolder(true);
            if (folder is null)
            {
                return Problem("Jellyfin could not open the collections folder.");
            }

            var path = Path.Combine(folder.Path, fileSystem.GetValidFilename(name) + " [boxset]");
            var existing = hierarchy.GetCollections().FirstOrDefault(collection =>
                string.Equals(collection.Name, name, StringComparison.OrdinalIgnoreCase)
                || fileSystem.AreEqual(path, collection.Path));
            if (existing is not null)
            {
                return parent.LinkedChildren.Any(link => link.ItemId == existing.Id)
                    ? new CollectionEntry(existing.Id, existing.Name, [])
                    : Conflict("A collection already uses this name. Choose another name or link the existing collection.");
            }

            if (Directory.Exists(path))
            {
                return Conflict("A folder already uses this name. Choose a different name.");
            }

            var group = await collections.CreateCollectionAsync(new CollectionCreationOptions
            {
                Name = name,
                IsLocked = true
            });

            await collections.AddToCollectionAsync(parentId, [group.Id]);
            return new CollectionEntry(group.Id, group.Name, []);
        }
        finally
        {
            hierarchy.EditLock.Release();
        }
    }

    public sealed record CollectionEntry(Guid Id, string Name, Guid[] ChildIds);

    public sealed record GroupRequest(string? Name);
}
