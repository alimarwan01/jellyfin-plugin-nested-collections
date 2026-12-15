using System.Text.Json;
using MediaBrowser.Common.Configuration;

namespace Jellyfin.Plugin.NestedCollections;

public sealed record CollectionRow(string Kind, string? Title, Guid[] ItemIds);

public sealed class CollectionLayouts(IApplicationPaths paths)
{
    private readonly string _path = Path.Combine(paths.PluginConfigurationsPath, "NestedCollections.layouts.json");
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public async Task<CollectionRow[]?> GetAsync(Guid collectionId, CancellationToken cancellationToken)
    {
        var layouts = await ReadAsync(cancellationToken);
        return layouts.GetValueOrDefault(collectionId);
    }

    public async Task SaveAsync(Guid collectionId, CollectionRow[]? rows, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            var layouts = await ReadAsync(cancellationToken);
            if (rows is null)
            {
                layouts.Remove(collectionId);
            }
            else
            {
                layouts[collectionId] = rows;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temporaryPath = _path + ".tmp";
            try
            {
                await using (var output = File.Create(temporaryPath))
                {
                    await JsonSerializer.SerializeAsync(output, layouts, cancellationToken: cancellationToken);
                }

                File.Move(temporaryPath, _path, overwrite: true);
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task<Dictionary<Guid, CollectionRow[]>> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
        {
            return [];
        }

        await using var input = new FileStream(_path, FileMode.Open, FileAccess.Read,
            FileShare.Read | FileShare.Delete, bufferSize: 4096, useAsync: true);
        return await JsonSerializer.DeserializeAsync<Dictionary<Guid, CollectionRow[]>>(
            input, cancellationToken: cancellationToken) ?? [];
    }
}
