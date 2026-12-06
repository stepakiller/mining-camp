using Leopotam.EcsProto;
using UnityEngine;

public sealed class MiningCamp : MonoBehaviour
{
    [SerializeField] private Camera view;
    [SerializeField] private Transform hub;
    [SerializeField] private Transform[] deposits;
    [SerializeField] private Transform[] workers;
    private readonly CampAspect camp = new();
    private ProtoWorld world;
    private ProtoSystems systems;
    private GatherResources gathering;
    private Vector2 dragStart;
    private bool dragging;

    private void Start()
    {
        world = new ProtoWorld(camp);
        for (int i = 0; i < workers.Length; i++)
        {
            ref Worker worker = ref camp.Workers.NewEntity(out _);
            worker.View = workers[i];
            worker.Selection = workers[i].Find("Selection").gameObject;
            float angle = i * Mathf.PI * 2f / workers.Length;
            worker.Slot = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.65f;
        }
        gathering = new GatherResources(camp, hub);
        systems = new ProtoSystems(world);
        systems.AddSystem(new MoveWorkers(camp)).AddSystem(gathering).Init();
    }

    private void Update()
    {
        Vector2 cursor = Input.mousePosition;
        if (Input.GetMouseButtonDown(0) && cursor.y < Screen.height - 70)
        {
            dragStart = cursor;
            dragging = true;
        }
        if (dragging && Input.GetMouseButtonUp(0))
        {
            Select(cursor);
            dragging = false;
        }
        if (Input.GetMouseButtonDown(1) && cursor.y < Screen.height - 70)
            Command(cursor);
        systems.Run();
    }

    private void Select(Vector2 cursor)
    {
        bool click = (cursor - dragStart).sqrMagnitude < 64f;
        Rect bounds = Bounds(dragStart, cursor);
        float closest = 26f * 26f;
        ProtoEntity nearest = default;
        bool found = false;
        foreach (ProtoEntity entity in camp.All)
        {
            ref Worker worker = ref camp.Workers.Get(entity);
            Vector2 point = view.WorldToScreenPoint(worker.View.position);
            float distance = (point - cursor).sqrMagnitude;
            if (click && distance < closest)
            {
                nearest = entity;
                closest = distance;
                found = true;
            }
            worker.Selected = !click && bounds.Contains(point);
        }
        if (found)
            camp.Workers.Get(nearest).Selected = true;
        foreach (ProtoEntity entity in camp.All)
        {
            ref Worker worker = ref camp.Workers.Get(entity);
            worker.Selection.SetActive(worker.Selected);
        }
    }

    private void Command(Vector2 cursor)
    {
        Ray ray = view.ScreenPointToRay(cursor);
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance))
            return;
        Vector3 point = ray.GetPoint(distance);
        if (Mathf.Abs(point.x) > 15f || Mathf.Abs(point.z) > 9f)
            return;
        Transform deposit = null;
        foreach (Transform source in deposits)
        {
            if ((source.position - point).sqrMagnitude < 2.4f)
                deposit = source;
        }
        int count = 0;
        foreach (ProtoEntity entity in camp.All)
            if (camp.Workers.Get(entity).Selected)
                count++;
        foreach (ProtoEntity entity in camp.All)
        {
            ref Worker worker = ref camp.Workers.Get(entity);
            if (!worker.Selected)
                continue;
            worker.Deposit = deposit;
            worker.Order = Order.Move;
            worker.Target = count == 1 ? point : point + worker.Slot;
            if (deposit != null)
            {
                worker.Order = worker.Carrying ? Order.ToBase : Order.ToDeposit;
                worker.Target = (worker.Carrying ? hub.position : deposit.position) + worker.Slot;
            }
        }
    }

    private void OnGUI()
    {
        if (gathering == null)
            return;
        GUI.Box(new Rect(8, 8, 182, 63), "");
        GUI.Label(new Rect(19, 15, 160, 25), $"Ore delivered: {gathering.Stock}");
        GUI.Label(new Rect(19, 38, 160, 25), "Mining Camp");
        GUI.Box(new Rect(198, 8, 393, 38), "");
        GUI.Label(new Rect(209, 15, 376, 25), "Left click / drag: select    Right click: move or mine");

        if (dragging)
        {
            Vector2 cursor = Input.mousePosition;
            Rect box = Bounds(new Vector2(dragStart.x, Screen.height - dragStart.y),
                new Vector2(cursor.x, Screen.height - cursor.y));
            GUI.color = new Color(0.35f, 0.85f, 1f, 0.32f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }

    private static Rect Bounds(Vector2 a, Vector2 b) =>
        Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

    private void OnDestroy()
    {
        systems?.Destroy();
        world?.Destroy();
    }
}
