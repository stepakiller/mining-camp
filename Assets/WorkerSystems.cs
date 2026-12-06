using Leopotam.EcsProto;
using UnityEngine;

internal enum Order { Idle, Move, ToDeposit, Mining, ToBase }

internal struct Worker
{
    public Transform View;
    public GameObject Selection;
    public Vector3 Target;
    public Vector3 Slot;
    public Transform Deposit;
    public Order Order;
    public float MineTime;
    public bool Carrying;
    public bool Selected;
}

internal sealed class CampAspect : IProtoAspect
{
    public readonly ProtoPool<Worker> Workers = new();
    public readonly ProtoIt All = new(new[] { typeof(Worker) });
    private ProtoWorld world;
    public void Init(ProtoWorld value)
    {
        world = value;
        world.AddAspect(this);
        world.AddPool(Workers);
    }
    public void PostInit() => All.Init(world);
    public ProtoWorld World() => world;
}

internal sealed class MoveWorkers : IProtoRunSystem
{
    private readonly CampAspect camp;
    public MoveWorkers(CampAspect camp) => this.camp = camp;
    public void Run()
    {
        foreach (ProtoEntity entity in camp.All)
        {
            ref Worker worker = ref camp.Workers.Get(entity);
            if (worker.Order == Order.Idle || worker.Order == Order.Mining)
                continue;
            worker.View.position = Vector3.MoveTowards(worker.View.position, worker.Target, 4.5f * Time.deltaTime);
            if (worker.Order == Order.Move && worker.View.position == worker.Target)
                worker.Order = Order.Idle;
        }
    }
}

internal sealed class GatherResources : IProtoRunSystem
{
    private readonly CampAspect camp;
    private readonly Transform hub;
    public int Stock { get; private set; }

    public GatherResources(CampAspect camp, Transform hub)
    {
        this.camp = camp;
        this.hub = hub;
    }

    public void Run()
    {
        foreach (ProtoEntity entity in camp.All)
        {
            ref Worker worker = ref camp.Workers.Get(entity);
            if (worker.Order == Order.ToDeposit && worker.View.position == worker.Target)
            {
                worker.Order = Order.Mining;
                worker.MineTime = 0.9f;
            }
            if (worker.Order == Order.Mining)
            {
                worker.MineTime -= Time.deltaTime;
                if (worker.MineTime <= 0f)
                {
                    worker.Carrying = true;
                    worker.Order = Order.ToBase;
                    worker.Target = hub.position + worker.Slot;
                }
            }
            if (worker.Order == Order.ToBase && worker.View.position == worker.Target)
            {
                Stock += 5;
                worker.Carrying = false;
                worker.Target = worker.Deposit.position + worker.Slot;
                worker.Order = Order.ToDeposit;
            }
        }
    }
}
