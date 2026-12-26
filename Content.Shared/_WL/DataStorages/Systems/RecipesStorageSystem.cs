using System.Numerics;
using System.Linq;
using Content.Shared.Research;
using Content.Shared.Research.Components;
using Content.Shared.Research.Prototypes;
using Content.Shared._WL.DataStorages.Components;
using Content.Shared._WL.DataStorages.Prototypes;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Containers;

namespace Content.Shared._WL.DataStorages.Systems;

public sealed class RecipesStorageSystem : BaseXStorageSystem<RecipesStorageComponent>
{
    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<RecipesStorageComponent>(RecipesReaderUiKey.Key, subs =>
        {
            subs.Event<RecipesTransferMessage>(OnRecipesTransferMessage);
        });
    }

    private void OnRecipesTransferMessage(Entity<RecipesStorageComponent> ent, ref RecipesTransferMessage args)
    {
        if (!TryComp<DataReaderComponent>(ent, out var reader) ||
                !ItemSlots.TryGetSlot(ent.Owner, reader.SlotId, out var itemSlot) ||
                itemSlot.Item is not { } disk)
            return;

        EntityUid storage = args.Direction ? ent : disk;
        EntityUid recipient = args.Direction ? disk : ent;

        var storageComp = args.Direction ? ent.Comp : null;
        var recipientComp = args.Direction ? null : ent.Comp;

        var recipes = args.Recipes;

        if (args.Copy)
            TryWriteRecipes(recipient, ref recipes, out _, recipientComp);
        else
            TryTransferRecipes(storage, recipient, ref recipes, out _, storageComp, recipientComp);

        UpdateReaderInterface(ent);
    }

    public bool CanWriteRecipes(
            EntityUid uid,
            List<ProtoId<LatheRecipePrototype>> writeRecipes,
            RecipesStorageComponent? storage = null)
    {
        if (!Resolve(uid, ref storage))
            return false;

        if (storage.SizePerTech <= 0)
            return true;

        return (storage.Size - storage.ExpiredSize >= writeRecipes.Count * storage.SizePerTech);
    }

    public bool TryWriteRecipes(
            EntityUid uid,
            ref List<ProtoId<LatheRecipePrototype>> writeRecipes,
            out List<ProtoId<LatheRecipePrototype>> writedRecipes,
            RecipesStorageComponent? storage = null)
    {
        writedRecipes = new List<ProtoId<LatheRecipePrototype>>();

        if (!Resolve(uid, ref storage))
            return false;

        if (writeRecipes.Count == 0)
            return true;

        var allowedRecipesCount = storage.SizePerTech > 0
            ? ((storage.Size - storage.ExpiredSize) / storage.SizePerTech).Int()
            : writeRecipes.Count;

        writedRecipes = writeRecipes.GetRange(0, Math.Min(writeRecipes.Count, allowedRecipesCount));

        foreach (var recipe in new List<ProtoId<LatheRecipePrototype>>(writedRecipes))
        {
            if (storage.Recipes.Contains(recipe))
                writedRecipes.Remove(recipe);
            else
            {
                writeRecipes.Remove(recipe);
                storage.Recipes.Add(recipe);
            }
        }

        RefreshStorage(uid, storage);

        var ev = new RecipesWritedEvent(writedRecipes);
        RaiseLocalEvent(uid, ref ev);

        return true;
    }

    public bool TryDeleteRecipes(
            EntityUid uid,
            ref List<ProtoId<LatheRecipePrototype>> deleteRecipes,
            out List<ProtoId<LatheRecipePrototype>> deletedRecipes,
            RecipesStorageComponent? storage = null)
    {
        deletedRecipes = new List<ProtoId<LatheRecipePrototype>>();

        if (!Resolve(uid, ref storage))
            return false;

        if (deleteRecipes.Count == 0)
            return true;

        foreach (var recipe in new List<ProtoId<LatheRecipePrototype>>(deleteRecipes))
        {
            if (storage.Recipes.Remove(recipe))
            {
                deleteRecipes.Remove(recipe);
                deletedRecipes.Add(recipe);
            }
        }

        RefreshStorage(uid, storage);

        return true;
    }

    public bool TryTransferRecipes(
            EntityUid sourceUid,
            EntityUid recipientUid,
            ref List<ProtoId<LatheRecipePrototype>> transferRecipes,
            out List<ProtoId<LatheRecipePrototype>> tranferedRecipes,
            RecipesStorageComponent? sourceStorage = null,
            RecipesStorageComponent? recipientStorage = null)
    {
        tranferedRecipes = new List<ProtoId<LatheRecipePrototype>>();

        if (!Resolve(sourceUid, ref sourceStorage) || !Resolve(recipientUid, ref recipientStorage))
            return false;

        if (transferRecipes.Count == 0)
            return true;

        if (!TryDeleteRecipes(sourceUid, ref transferRecipes, out var deletedRecipes, sourceStorage))
            return false;

        if (!TryWriteRecipes(recipientUid, ref deletedRecipes, out var writedRecipes, recipientStorage))
            return false;

        if (!TryWriteRecipes(sourceUid, ref deletedRecipes, out var returnedRecipes, sourceStorage))
            return false;

        transferRecipes.AddRange(returnedRecipes);

        return true;
    }

    protected override void RefreshLocalSize(Entity<RecipesStorageComponent> ent) =>
        ent.Comp.ExpiredSize = ent.Comp.Recipes.Count * ent.Comp.SizePerTech;

    protected override void UpdateReaderInterface(EntityUid uid, RecipesStorageComponent? storage = null, DataReaderComponent? reader = null)
    {
        if (!Resolve(uid, ref storage, ref reader, false))
            return;

        if (!ItemSlots.TryGetSlot(uid, reader.SlotId, out var itemSlot))
            return;

        var portState = PortState.Empty;
        var diskRecipes = new List<ProtoId<LatheRecipePrototype>>();

        if (itemSlot.Item is { } disk)
        {
            portState = PortState.WrongFormat;
            if (TryComp<RecipesStorageComponent>(disk, out var diskStorage))
            {
                diskRecipes = diskStorage.Recipes;

                if (TryComp<DataStorageComponent>(disk, out var dataStorage))
                    portState = dataStorage.WriteAllowed ? PortState.ReadWrite : PortState.ReadOnly;
            }
        }

        var state = new RecipesReaderBoundUserInterfaceState(portState, storage.Recipes, diskRecipes);

        UI.SetUiState(uid, RecipesReaderUiKey.Key, state);
    }
}
