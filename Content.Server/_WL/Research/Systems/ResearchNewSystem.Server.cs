using System.Linq;
using Content.Server.Power.EntitySystems;
using Content.Shared._WL.DataStorages.Components;
using Content.Shared._WL.Research;
using Content.Shared._WL.Research.Components;
using Content.Shared._WL.Research.Prototypes;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Server._WL.Research.Systems;

public sealed partial class ResearchSystemNew
{
    private void InitializeServer()
    { }

    [SubscribeLocalEvent]
    private void OnServerStartup(Entity<ResearchServerNewComponent> ent, ref ComponentStartup args)
    {
        if (TryComp<PointsDataStorageComponent>(ent, out var storage))
        {
            foreach (var type in storage.AllowedPointsTypes)
            {
                ent.Comp.PointsStatistic.TryAdd(type, (0, 0));
            }
        }

        var unusedId = EntityQuery<ResearchServerNewComponent>(true)
            .Max(s => s.Id) + 1;
        ent.Comp.Id = unusedId;

        Dirty(ent, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnServerShutdown(Entity<ResearchServerNewComponent> ent, ref ComponentShutdown args)
    {
        foreach (var client in new List<EntityUid>(ent.Comp.Clients))
        {
            UnregisterClient(client, ent, dirtyServer: false);
        }
    }

    private bool CanRun(EntityUid uid)
    {
        return this.IsPowered(uid, EntityManager);
    }

    private void UpdateServer(EntityUid uid, int time, ResearchServerNewComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        if (!CanRun(uid))
            return;

        if (TryComp<ResearchDataServerComponent>(uid, out var dataServer))
            MakeResearch(uid, component, dataServer);

        if (TryComp<TechnologyServerComponent>(uid, out var techServer))
            TryUpdateResearches(uid, component, techServer);

        var ev = new ResearchServerNewUpdatedEvent();
        foreach (var client in component.Clients)
        {
            RaiseLocalEvent(client, ref ev);
        }
    }

    private void TryUpdateResearches(EntityUid uid, ResearchServerNewComponent? server = null, TechnologyServerComponent? techServer = null)
    {
        if (!Resolve(uid, ref server) || !Resolve(uid, ref techServer))
            return;

        UpdateResearchesProgress(uid, techServer, server);
        UpdateResearchesStatus(uid, techServer, server);
    }

    private void MakeResearch(
            EntityUid ent,
            ResearchServerNewComponent? server = null,
            ResearchDataServerComponent? data = null)
    {
        if (!Resolve(ent, ref server, ref data))
            return;

        foreach (var (key, (maxValue, _)) in server.PointsStatistic)
        {
            server.PointsStatistic[key] = (maxValue, 0);
        }

        var ev = new GetServerResearchEvent(ent);
        foreach (var client in server.Clients)
        {
            RaiseLocalEvent(client, ref ev);
        }

        foreach (var (categoryId, dataFrame) in ev.ResearchData)
        {
            TryProcessResearchData(ent, categoryId, dataFrame.Data, dataFrame.GetPoints(), server, data);
        }

        Dirty(ent, server);
    }

    public bool TryProcessResearchData(
            EntityUid uid,
            ProtoId<ResearchCategoryPrototype> categoryId,
            Dictionary<ProtoId<ResearchTypePrototype>, FixedPoint4> rawData,
            ResearchPointsSpecifier pointsVecRatio,
            ResearchServerNewComponent? server = null,
            ResearchDataServerComponent? data = null)
    {
        if (!Resolve(uid, ref server, ref data) || pointsVecRatio.Empty)
            return false;

        if (!data.ResearchedData.ContainsKey(categoryId))
        {
            var category = ProtoMan.Index(categoryId);
            data.ResearchedData.Add(categoryId, new ResearchField(category.ResearchTypes.ToArray(), category.MaxPoints));
        }

        var addValue = data.ResearchedData[categoryId].ResearchData(rawData, pointsVecRatio.GetTotal());

        if (!TryModifyPoints(uid, addValue * pointsVecRatio.Normalize(), true, server))
            return false;

        return true;
    }

    public bool TryProcessSimpleData(
            EntityUid uid,
            string dataSign,
            ResearchPointsSpecifier points,
            ResearchServerNewComponent? server = null,
            ResearchDataServerComponent? data = null)
    {
        if (!Resolve(uid, ref server, ref data) || points.Empty)
            return false;

        if (!data.SimpleData.Add(dataSign))
            return false;

        return TryModifyPoints(uid, points, false, server);
    }

    private bool TryModifyPoints(EntityUid uid, ResearchPointsSpecifier pointsData, bool modifyStatistic = false, ResearchServerNewComponent? server = null, PointsDataStorageComponent? storage = null)
    {
        if (!Resolve(uid, ref server) || !Resolve(uid, ref storage))
            return false;

        _pointsStorage.TryWritePoints(uid, ref pointsData, out var writedData, storage);

        if (!modifyStatistic)
            return true;

        foreach (var (type, value) in writedData.PointsDict)
        {
            if (!server.PointsStatistic.ContainsKey(type))
                continue;

            if (modifyStatistic)
            {
                var (maxPoints, pointsPS) = server.PointsStatistic[type];
                server.PointsStatistic[type] = (maxPoints + value, pointsPS + value);
            }
        }

        Dirty(uid, server);

        return true;
    }

    public void RegisterClient(EntityUid client, EntityUid server, ResearchClientNewComponent? clientComponent = null,
        ResearchServerNewComponent? serverComponent = null,  bool dirtyServer = true)
    {
        if (!Resolve(client, ref clientComponent, false) || !Resolve(server, ref serverComponent, false))
            return;

        if (serverComponent.Clients.Contains(client))
            return;

        serverComponent.Clients.Add(client);
        clientComponent.Server = server;

        if (dirtyServer && !TerminatingOrDeleted(server))
            Dirty(server, serverComponent);

        var ev = new ResearchRegistrationNewChangedEvent(server);
        RaiseLocalEvent(client, ref ev);
    }

    public void UnregisterClient(EntityUid client, ResearchClientNewComponent? clientComponent = null, bool dirtyServer = true)
    {
        if (!Resolve(client, ref clientComponent))
            return;

        if (clientComponent.Server is not { } server)
            return;

        UnregisterClient(client, server, clientComponent, dirtyServer: dirtyServer);
    }

    public void UnregisterClient(EntityUid client, EntityUid server, ResearchClientNewComponent? clientComponent = null,
        ResearchServerNewComponent? serverComponent = null, bool dirtyServer = true)
    {
        if (!Resolve(client, ref clientComponent, false) || !Resolve(server, ref serverComponent, false))
            return;

        serverComponent.Clients.Remove(client);
        clientComponent.Server = null;

        if (dirtyServer && !TerminatingOrDeleted(server))
        {
            Dirty(server, serverComponent);
        }

        var ev = new ResearchRegistrationNewChangedEvent(null);
        RaiseLocalEvent(client, ref ev);
    }
}
