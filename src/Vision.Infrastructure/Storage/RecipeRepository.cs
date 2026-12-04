using System.Text.Json;
using Vision.Core.Models;

namespace Vision.Infrastructure.Storage;

/// <summary>每次发布生成新的 JSON 文件；不覆盖已发布版本。</summary>
public sealed class RecipeRepository
{
    private readonly AppPaths paths;
    private readonly JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
    private readonly SemaphoreSlim publishLock = new(1, 1);

    public RecipeRepository(AppPaths paths) { this.paths = paths; }

    public async Task<IReadOnlyList<InspectionRecipe>> ReadAllAsync(CancellationToken cancellationToken = default)
    {
        List<InspectionRecipe> recipes = new();
        foreach (string file in Directory.EnumerateFiles(paths.Recipes, "*.json"))
        {
            string json = await File.ReadAllTextAsync(file, cancellationToken);
            InspectionRecipe recipe = JsonSerializer.Deserialize<InspectionRecipe>(json) ?? throw new InvalidDataException($"配方为空：{file}");
            recipe.Validate();
            recipes.Add(recipe);
        }
        return recipes.OrderBy(recipe => recipe.Name).ThenByDescending(recipe => recipe.Version).ToList();
    }

    public async Task<InspectionRecipe> PublishAsync(InspectionRecipe draft, CancellationToken cancellationToken = default)
    {
        InspectionRecipe copy = draft.Copy();
        copy.Validate();
        await publishLock.WaitAsync(cancellationToken);
        try
        {
            IReadOnlyList<InspectionRecipe> all = await ReadAllAsync(cancellationToken);
            int previousVersion = all.Where(recipe => recipe.Id == copy.Id).Select(recipe => recipe.Version).DefaultIfEmpty(0).Max();
            copy.Version = checked(previousVersion + 1);
            string destination = Path.Combine(paths.Recipes, $"{copy.Id}.v{copy.Version:D4}.json");
            string temporary = destination + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(copy, jsonOptions), cancellationToken);
                File.Move(temporary, destination, false);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
            return copy;
        }
        finally { publishLock.Release(); }
    }
}
