// WL-Changes: Partialing blueprint system, BirdScience

using Content.Shared.Research.Components;
using Content.Shared._WL.DataStorages.Components;

namespace Content.Shared.Research.Systems;

public sealed partial class BlueprintSystem
{
    [SubscribeLocalEvent]
    private void OnRecipesWrited(Entity<BlueprintComponent> ent, ref RecipesWritedEvent args)
    {
        ent.Comp.ProvidedRecipes.UnionWith(args.Recipes);

        Dirty(ent, ent.Comp);
    }
}
