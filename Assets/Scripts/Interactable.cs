using System.Collections.Generic;
using UnityEngine;

// Put this on anything the player can interact with. The player finds it through 1..n child colliders
// (e.g. the handles of a box); this object's own collider is not used for interaction.
// What actually happens on interact is the Interaction strategy picked with `type` in the Inspector.
public class Interactable : MonoBehaviour
{
    public InteractionType type = InteractionType.Toggle;

    [Tooltip("Child colliders the player can interact through. Leave empty to use every collider on the children.")]
    public List<Collider2D> colliders = new List<Collider2D>();

    // The strategy instance. Its settings show up under this field in the Inspector.
    [SerializeReference] public Interaction interaction;

    // Players that currently have this as their closest interactable (both can at once in co-op).
    private readonly List<Player> focusedBy = new List<Player>();

    void OnValidate()
    {
        // Swap the strategy when the dropdown changes (keeps its settings if the type is unchanged)
        Interaction fresh = Interaction.Create(type);
        if (interaction == null || interaction.GetType() != fresh.GetType()) interaction = fresh;
    }

    void Awake()
    {
        OnValidate(); // objects added from code never went through the Inspector
        interaction.Init(this);

        // Only child colliders are interaction zones; this object's own collider is its physical body
        if (colliders.Count == 0)
        {
            foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            {
                if (c.gameObject != gameObject) colliders.Add(c);
            }
        }

        if (colliders.Count == 0)
        {
            Debug.LogError($"{name}: Interactable needs at least one child object with a Collider2D to interact through.", this);
            enabled = false;
            return;
        }

        // Zones only mark an area for the player's check; they must never block or push anything
        foreach (Collider2D zone in colliders) zone.isTrigger = true;
    }

    // Is this one of the colliders the player may interact through?
    public bool Uses(Collider2D hit) => colliders.Contains(hit);

    public void Interact(Player player)
    {
        interaction.Interact(player);
    }

    public void SetFocused(Player player, bool focused)
    {
        if (focused)
        {
            if (!focusedBy.Contains(player)) focusedBy.Add(player);
            return;
        }
        focusedBy.Remove(player);
        interaction.FocusLost(player);
    }

    void FixedUpdate()
    {
        interaction.FixedTick();
    }

    void OnDisable()
    {
        interaction.Stop();
    }

    // Draws "[E]" (and/or the other player's key) above this object while a player is in range
    void OnGUI()
    {
        if (focusedBy.Count == 0)
        {
            return;
        }

        // Above the combined top of all interaction colliders
        Bounds bounds = colliders[0].bounds;
        foreach (Collider2D c in colliders) bounds.Encapsulate(c.bounds);

        Vector3 top = new Vector3(bounds.center.x, bounds.max.y + 0.3f);
        Vector3 screen = Camera.main.WorldToScreenPoint(top);

        string text = "";
        foreach (Player player in focusedBy)
        {
            // Each player's key is shown in that player's sprite colour
            Color color = player.TryGetComponent(out SpriteRenderer sprite) ? sprite.color : Color.white;
            text += $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>[{player.InteractKey}]</color> ";
        }

        GUIStyle style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
        GUI.Label(new Rect(screen.x - 100, Screen.height - screen.y - 10, 200, 20), text.Trim(), style);
    }
}
