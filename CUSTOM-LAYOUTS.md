# Custom collection layouts

The updated Nested Collections plugin stores the rows for each collection. Open **Dashboard → Plugins → Nested Collections → Settings**, choose a parent collection, and use **Collection rows** to reorder the standard rows or add a named row. Search for movies, series, or collections. Select **Show seasons** on a series to add individual seasons at different points in the same row. The order of the entries in the editor is the order returned to clients.

Compatible clients fetch the saved layout when the collection opens. Restoring the default layout returns the client to its own standard collection page.

## Build coverage

| Client | Delivery |
| --- | --- |
| Jellyfin Server 12.2 | Install the Nested Collections 1.1.0 ZIP into the Jellyfin server's plugin directory in place of the earlier version. The install paths match the original plugin. Restart Jellyfin after replacing the plugin. |
| Jellyfin Web 12.2 | Use the custom Web archive as the server's web client directory. The archive expands to a `dist` directory. Configure Jellyfin to serve that directory, or mount it over the image's web directory. Keep the Web and Server versions matched. |
| LG webOS and other apps that load the server's Web frontend | Connect to a server serving the custom Web frontend. LG webOS is a wrapper for the hosted Web client. Individual devices and apps need a playback and remote-control check. |
| Roku | Use the developer-mode ZIP and the upstream [Roku sideloading guide](https://github.com/jellyfin/jellyfin-roku/blob/master/docs/DEVGUIDE.md). The ZIP compiled here. A physical Roku was unavailable for testing. |
| Android TV and Fire TV | Sideload the signed preview APK. It appears as **Jellyfin Debug** and can be installed alongside the store app. It is built from the v0.20.2 source and includes 32-bit and 64-bit ARM binaries. |
| Swiftfin for iPhone, iPad, and Apple TV | The shared source patch is included. Building, signing, and testing require a Mac with Xcode. |
| Samsung Tizen | The prepared application directory includes the custom Web frontend. Packaging for a TV requires an appropriate Tizen certificate profile and device setup. Follow the upstream [Tizen build instructions](https://github.com/jellyfin/jellyfin-tizen#build-wgt). |
| Other clients | Native Kodi add-ons and other independent clients need their own support. Stock apps with bundled Web assets need packages built with the modified Web assets. |

These are preview builds. They have no app store or server plugin update feed. Updating the saved layout and updating the installed app are independent operations. Your live Jellyfin installation has not been changed.

## Android TV preview

The APK signature and TV launcher entry were verified. The compiled app's row model decoded an authenticated response from an isolated Jellyfin 12.2 server and kept the saved row and item order. Navigation, playback, and remote controls still need a check on a physical Android TV or Fire TV.

Install the Jellyfin 12.2 layout plugin on your server before testing custom rows. Connect **Jellyfin Debug** to that server and open a collection with a saved layout.

## Source revisions

Apply each source patch from the root of the corresponding upstream checkout with `git apply PATH_TO_PATCH`.

| Patch | Upstream revision |
| --- | --- |
| Web | Jellyfin Web v12.2 (`61b1f890365ad15138e943e694af723c1d47df2a`) |
| Android TV | Jellyfin for Android TV v0.20.2 (`9e391bc3e624e3152799df47db252d559c738c9e`) |
| Roku | Jellyfin Roku `f24cc504ab816b69a4447d201542b0c56a75f10a` |
| Swiftfin | Swiftfin `59e5bd580699f52e0c5a270dad46913cd0adad01` |
| Tizen wrapper | Jellyfin Tizen `31408c121e34e73c9f50c4e201c05e95140675df`, built with the patched Web source |
