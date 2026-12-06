using UnityEngine;

public class DoorController : MonoBehaviour
{
    public StructureId structure;
    [Tooltip("The part that moves. Leave empty to move this object.")]
    public Transform door;
    public float dropDistance = 4f;
    public float duration = 3f;
    public AudioClip openSound;

    Vector3 closedPos;
    Vector3 openPos;
    float speed;
    bool opening;

    void Awake()
    {
        if (door == null) door = transform;
        closedPos = door.position;
        openPos = closedPos + Vector3.down * dropDistance;
        speed = duration > 0f ? dropDistance / duration : float.MaxValue;
    }

    void Start()
    {
        var gs = GameState.Instance;
        if (gs != null)
        {
            gs.OnDoorUnlocked += HandleUnlocked;
            gs.OnStateLoaded += Refresh;
        }
        Refresh();
    }

    void OnDestroy()
    {
        var gs = GameState.Instance;
        if (gs != null)
        {
            gs.OnDoorUnlocked -= HandleUnlocked;
            gs.OnStateLoaded -= Refresh;
        }
    }

    // Snap to the correct state with no animation (scene start, load, reset)
    void Refresh()
    {
        opening = false;
        var gs = GameState.Instance;
        bool unlocked = gs != null && gs.IsDoorUnlocked(structure);
        door.position = unlocked ? openPos : closedPos;
    }

    void HandleUnlocked(StructureId s)
    {
        if (s != structure) return;
        opening = true;
        if (openSound != null)
            AudioSource.PlayClipAtPoint(openSound, door.position);
    }

    void Update()
    {
        if (!opening) return;
        door.position = Vector3.MoveTowards(door.position, openPos, speed * Time.deltaTime);
        if ((door.position - openPos).sqrMagnitude < 0.0001f) opening = false;
    }
}