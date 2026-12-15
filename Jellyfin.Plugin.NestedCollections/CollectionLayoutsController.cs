using Jellyfin.Data.Enums;
using MediaBrowser.Common.Api;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Querying;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.NestedCollections;

[ApiController]
[Authorize]
[Route("NestedCollections/{collectionId:guid}/Layout")]
public sealed class CollectionLayoutsController(
    CollectionLayouts layouts, ILibraryManager library, IUserManager users, IDtoService dtoService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<RenderedRow[]>> Get(Guid collectionId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("Jellyfin-UserId")?.Value, out var userId)
            || users.GetUserById(userId) is not { } user
            || library.GetItemById<BoxSet>(collectionId, user) is not { } collection)
        {
            return NotFound();
        }

        var layout = await layouts.GetAsync(collectionId, cancellationToken);
        if (layout is null)
        {
            return NotFound();
        }

        var memberRows = layout.Any(row => row.Kind != "Custom")
            ? collection.GetChildren(user, true, new InternalItemsQuery(user)).ToArray()
            : [];
        var options = new DtoOptions(false)
        {
            Fields = [ItemFields.PrimaryImageAspectRatio],
            ImageTypeLimit = 1
        };
        var rows = new List<RenderedRow>(layout.Length);
        foreach (var row in layout)
        {
            var items = row.Kind switch
            {
                "Collections" => memberRows.Where(item => item.GetBaseItemKind() == BaseItemKind.BoxSet),
                "Movies" => memberRows.Where(item => item.GetBaseItemKind() == BaseItemKind.Movie),
                "Series" => memberRows.Where(item => item.GetBaseItemKind() == BaseItemKind.Series),
                "Other" => memberRows.Where(item => item.GetBaseItemKind() is not
                    (BaseItemKind.BoxSet or BaseItemKind.Movie or BaseItemKind.Series)),
                _ => row.ItemIds.Select(id => library.GetItemById<BaseItem>(id, user)).OfType<BaseItem>()
            };
            var visible = items.ToList();
            if (visible.Count > 0)
            {
                rows.Add(new(row.Kind, row.Title, dtoService.GetBaseItemDtos(visible, options, user)));
            }
        }

        return rows.ToArray();
    }

    [HttpGet("Settings")]
    [Authorize(Policy = Policies.RequiresElevation)]
    public async Task<ActionResult<CollectionRow[]>> GetSettings(Guid collectionId, CancellationToken cancellationToken)
    {
        if (library.GetItemById(collectionId) is not BoxSet)
        {
            return NotFound();
        }

        return await layouts.GetAsync(collectionId, cancellationToken)
            ?? [new("Movies", null, []), new("Series", null, []), new("Collections", null, []), new("Other", null, [])];
    }

    [HttpPut("Settings")]
    [Authorize(Policy = Policies.RequiresElevation)]
    public async Task<IActionResult> Put(Guid collectionId, CollectionRow[] rows, CancellationToken cancellationToken)
    {
        if (library.GetItemById(collectionId) is not BoxSet)
        {
            return NotFound();
        }

        if (rows.Length > 30)
        {
            return BadRequest("A collection can have up to 30 rows.");
        }

        var kinds = new HashSet<string>();
        foreach (var row in rows)
        {
            if (row is null || row.ItemIds is null || row.Title?.Length > 100)
            {
                return BadRequest("Each row needs a valid title and item list.");
            }

            if (row.Kind == "Custom")
            {
                if (string.IsNullOrWhiteSpace(row.Title) || row.ItemIds.Length is 0 or > 500
                    || row.ItemIds.Contains(collectionId) || row.ItemIds.Contains(Guid.Empty)
                    || row.ItemIds.Distinct().Count() != row.ItemIds.Length)
                {
                    return BadRequest("A custom row needs a title and up to 500 unique items.");
                }
            }
            else if (row.Kind is not ("Collections" or "Movies" or "Series" or "Other")
                || row.ItemIds.Length != 0 || !kinds.Add(row.Kind))
            {
                return BadRequest("Each standard row can appear once and uses the collection's items.");
            }
        }

        await layouts.SaveAsync(collectionId, rows, cancellationToken);
        return NoContent();
    }

    [HttpDelete("Settings")]
    [Authorize(Policy = Policies.RequiresElevation)]
    public async Task<IActionResult> Reset(Guid collectionId, CancellationToken cancellationToken)
    {
        if (library.GetItemById(collectionId) is not BoxSet)
        {
            return NotFound();
        }

        await layouts.SaveAsync(collectionId, null, cancellationToken);
        return NoContent();
    }

    public sealed record RenderedRow(string Kind, string? Title, IReadOnlyList<BaseItemDto> Items);
}
