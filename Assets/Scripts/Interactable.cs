using System.Collections.Generic;
using UnityEngine;

// Put this on anything the player can interact with. It needs a Collider2D so the player can find it.
public class Interactable : MonoBehaviour
{
    // Players that currently have this as their closest interactable (both can at once in co-op).
    private readonly List<Player> focusedBy = new List<Player>();
    private Collider2D col;

    void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    public virtual void Interact(Player player)
    {
        if (TryGetComponent(out SpriteRenderer sprite))
            sprite.color = sprite.color == Color.white ? Color.yellow : Color.white;
    }

    public void SetFocused(Player player, bool focused)
    {
        if (focused && !focusedBy.Contains(player)) focusedBy.Add(player);
        if (!focused) focusedBy.Remove(player);
    }

    // Draws "[E]" (and/or the other player's key) above this object while a player is in range
    void OnGUI()
    {
        if (focusedBy.Count == 0)
        {
            return;
        }

        Vector3 top = new Vector3(col.bounds.center.x, col.bounds.max.y + 0.3f);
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
