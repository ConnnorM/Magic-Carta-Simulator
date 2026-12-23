using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
public class HoverOverlay : MonoBehaviour
{
    [SerializeField] private Image ghostImage;      // the translucent copy of the card art
    [SerializeField] private Image borderImage;    // the colored background (inside SectorMask)
    [SerializeField] private Image sectorMask;     // the Filled image on the SectorMask object
    private RectTransform rt;
    
    // Cache the transform and immediately hide the effect (deactivate it)
    private void Awake()
    {
        rt = (RectTransform)transform;
        Hide();
    }

    // Whatever gameObject has this script (the Hover prefab) will be turned off
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void SetBorderSprite(Sprite sprite)
    {
        borderImage.sprite = sprite;
    }

    // Turn on the effect for a given card
    public void Show(CardView view)
    {
        // Get the transform from the card
        RectTransform cardRT = (RectTransform)view.transform;
        // Have the effect's transform/sizing match the card
        rt.position = cardRT.position;
        rt.rotation = cardRT.rotation;
        rt.sizeDelta = cardRT.rect.size;
        rt.localScale = cardRT.localScale;
        // Get the same image
        ghostImage.sprite = view.Card.art;
        ghostImage.enabled = true;
        // Turn on the instantiated prefab of the hover effect
        gameObject.SetActive(true);
    }
    
    // Used when multiple players hover the same card: keeps only the first fillAmount of the circle
    public void Show(CardView view, float fillAmount, bool showGhost)
    {
        // Make the overlay on the hovered view
        Show(view);
        sectorMask.fillAmount = fillAmount;
        ghostImage.enabled = showGhost;         // only draws the ghost once per card, not once per player
        transform.SetAsLastSibling();           // ensures that future overlays are drawn on top of earlier ones
    }
}