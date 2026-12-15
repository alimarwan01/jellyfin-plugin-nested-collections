# Nested Collections for Jellyfin

A Jellyfin Server 12.4 plugin for organizing collections into groups. It uses Jellyfin's native collection links. Client apps that browse nested collections can open them without an app update.

- Link existing collections inside a parent. A collection can belong to several parents.
- The main Collections library shows the top-level collections. A child returns to the main list when its last parent link is removed.
- Create a named group such as **Phase One** inside a collection such as **Marvel**. Add movies or shows to the group using Jellyfin's **Add to collection** menu.
- Unlinking leaves the collection and its media in Jellyfin.

## Version 1.1: custom collection rows

Version 1.1 adds **Collection rows** to the plugin settings. For each collection, an administrator can reorder the standard rows and add named rows of movies, series, seasons, or other collections. Apps need a patch to show these rows; other apps keep their standard collection page. [CUSTOM-LAYOUTS.md](CUSTOM-LAYOUTS.md) has the details and the exact upstream commit for each patch.

**No 1.1 packages are published yet.** This repository has the 1.1 source and patches only, and the v1.0.0 release does not include custom rows. Where CUSTOM-LAYOUTS.md mentions a 1.1.0 ZIP, Web archive, Roku ZIP, or Android APK, it describes local preview builds that cannot be downloaded here. The preview plugin was built for Jellyfin 12.2, but the source here targets 12.4.

| Component | Target |
| --- | --- |
| Plugin source | Jellyfin Server 12.4 (`targetAbi` 12.4.0.0) |
| [Web patch](patches/jellyfin-web-12.2-layouts.patch) | Jellyfin Web v12.2 |
| [Android TV patch](patches/android-tv-0.20.2-layouts.patch) | Jellyfin for Android TV v0.20.2 |
| [Roku patch](patches/roku-layouts.patch) | Jellyfin Roku commit `f24cc50` |
| [Swiftfin patch](patches/swiftfin-layouts.patch) | Swiftfin commit `59e5bd5`; not built or tested |

The plugin source and the Web patch target different Jellyfin versions, and the Web patch has not been ported to 12.4. Keep the Web and Server versions matched.

## Install

These steps install the published v1.0.0 release. For 1.1, use the manual build below.

1. Extract the release ZIP into the Jellyfin server's `plugins` directory. The files should be at `plugins/Nested Collections/Jellyfin.Plugin.NestedCollections.dll` and `plugins/Nested Collections/meta.json`. In the official Docker image, the plugin directory is usually `/config/plugins` inside the container.
2. Restart Jellyfin.
3. In Jellyfin Web, open **Dashboard → Plugins → Nested Collections → Settings** as an administrator. Choose an existing parent collection. Use **Link collection** for an existing child, or **Create group** to start a named group. Create any top-level collections in Jellyfin's regular Collections library.

For a manual build, run `dotnet build Jellyfin.Plugin.NestedCollections -c Release` with the .NET 10 SDK. Install the resulting DLL from `Jellyfin.Plugin.NestedCollections/bin/Release/net10.0/` together with the project's `meta.json`.

## Client behavior

The plugin filters collections when an app opens the Collections library by its Jellyfin library ID. Search, favorites, and the collection picker can still find nested collections. Apps with their own global collection list may still show them there.

Named groups appear as openable collection tiles. The app determines the rows and their layout. Showing the custom rows from version 1.1 requires a patched app.

Jellyfin stores the links and groups. If you uninstall the plugin, the main list goes back to showing nested collections as separate entries. You can unlink them before uninstalling if you want to remove those relationships as well.
