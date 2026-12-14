# Nested Collections for Jellyfin

A Jellyfin Server 12.4 plugin for organizing collections into groups. It uses Jellyfin's native collection links. Client apps that browse nested collections can open them without an app update.

- Link existing collections inside a parent. A collection can belong to several parents.
- The main Collections library shows the top-level collections. A child returns to the main list when its last parent link is removed.
- Create a named group such as **Phase One** inside a collection such as **Marvel**. Add movies or shows to the group using Jellyfin's **Add to collection** menu.
- Unlinking leaves the collection and its media in Jellyfin.

## Install

1. Extract the release ZIP into the Jellyfin server's `plugins` directory. The files should be at `plugins/Nested Collections/Jellyfin.Plugin.NestedCollections.dll` and `plugins/Nested Collections/meta.json`. In the official Docker image, the plugin directory is usually `/config/plugins` inside the container.
2. Restart Jellyfin.
3. In Jellyfin Web, open **Dashboard → Plugins → Nested Collections → Settings** as an administrator. Choose an existing parent collection. Use **Link collection** for an existing child, or **Create group** to start a named group. Create any top-level collections in Jellyfin's regular Collections library.

For a manual build, run `dotnet build Jellyfin.Plugin.NestedCollections -c Release` with the .NET 10 SDK. Install the resulting DLL from `Jellyfin.Plugin.NestedCollections/bin/Release/net10.0/` together with the project's `meta.json`.

## Client behavior

The plugin filters collections when an app opens the Collections library by its Jellyfin library ID. Search, favorites, and the collection picker can still find nested collections. Apps with their own global collection list may still show them there.

Named groups appear as openable collection tiles. The app determines the rows and their layout. Inline custom rows displaying each group's titles would require support in each Jellyfin client.

Jellyfin stores the links and groups. If you uninstall the plugin, the main list goes back to showing nested collections as separate entries. You can unlink them before uninstalling if you want to remove those relationships as well.
