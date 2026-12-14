using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Querying;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Jellyfin.Plugin.NestedCollections;

internal sealed class CollectionsLibraryFilter(
    ILibraryManager library,
    IUserManager users,
    CollectionHierarchy hierarchy) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var args = context.ActionArguments;
        object? Argument(string key) => args.TryGetValue(key, out var value) ? value : null;
        if (context.ActionDescriptor is ControllerActionDescriptor action
            && action.ControllerTypeInfo.FullName == "Jellyfin.Api.Controllers.ItemsController"
            && action.MethodInfo.Name is "GetItems" or "GetItemsByUserIdLegacy"
            && Argument("parentId") is Guid parentId
            && library.GetItemById(parentId) is IHasCollectionType { CollectionType: CollectionType.boxsets }
            && Argument("ids") is not Guid[] { Length: > 0 }
            && Argument("searchTerm") is not string { Length: > 0 }
            && Argument("isFavorite") is not true
            && (Argument("filters") is not ItemFilter[] filters
                || !filters.Any(filter => filter is ItemFilter.IsFavorite or ItemFilter.IsFavoriteOrLikes)))
        {
            // Use the user Jellyfin will query, so a hidden parent does not hide an otherwise visible child.
            var principal = context.HttpContext.User;
            Guid.TryParse(principal.FindFirst("Jellyfin-UserId")?.Value, out var userId);
            if (principal.IsInRole("Administrator") && Argument("userId") is Guid requestedUserId
                && requestedUserId != Guid.Empty)
            {
                userId = requestedUserId;
            }

            var user = userId == Guid.Empty ? null : users.GetUserById(userId);
            var collections = hierarchy.GetCollections(user);
            var nestedIds = CollectionHierarchy.GetLinks(collections).Values.SelectMany(children => children);
            var excludedIds = Argument("excludeItemIds") as Guid[] ?? [];

            // The normal query applies exclusions before sorting, pagination, and counting.
            args["excludeItemIds"] = excludedIds.Union(nestedIds).ToArray();
        }

        await next();
    }
}
