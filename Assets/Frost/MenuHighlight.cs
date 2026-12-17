using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Mouse and keyboard share the same selection, including the indicator bar.
[RequireComponent(typeof(Selectable))]
public sealed class MenuHighlight : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] Graphic border, face, label;
    [SerializeField] GameObject indicator;
    [SerializeField] Color activeBorder=new Color32(255,195,99,255);
    [SerializeField] Color activeFace=new Color32(52,78,87,255);
    Color rim, fill, ink;

    void Awake()
    {
        rim=border.color;
        fill=face.color;
        ink=label.color;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if(!EventSystem.current.alreadySelecting && GetComponent<Selectable>().IsInteractable())
            EventSystem.current.SetSelectedGameObject(gameObject,e);
    }
    public void OnSelect(BaseEventData e) => Highlight(true);
    public void OnDeselect(BaseEventData e) => Highlight(false);
    void OnDisable() => Highlight(false);
    void Highlight(bool active)
    {
        border.color=active ? activeBorder : rim;
        face.color=active ? activeFace : fill;
        label.color=active && indicator ? activeBorder : ink;
        if(indicator) indicator.SetActive(active);
    }
}
