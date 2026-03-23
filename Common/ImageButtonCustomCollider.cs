using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class ImageButtonCustomCollider : ImageButton
{
    private Collider2D coliller2D;
    protected override void Awake()
    {
        coliller2D = GetComponent<Collider2D>();
        base.Awake();
        img.raycastTarget = false;
        coliller2D.isTrigger = true;
    }
    public override bool Interactable
    {
        get
        {
            bool isInteractable = interactable;
            if (disabledInAutoPlayMode)
            {
                AutoplayTerminal.IfInstanceNotNull((autoplayTerminal) =>
                {
                    isInteractable = interactable && !autoplayTerminal.Active;
                });
            }
            return isInteractable && coliller2D.enabled;
        }
        set
        {
            interactable = coliller2D.enabled = value;
            if (slaveButton != null) slaveButton.Interactable = value;
        }
    }
}
