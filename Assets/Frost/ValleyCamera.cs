using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class ValleyCamera : MonoBehaviour
{
    public Transform target;
    public float panSpeed = 14;
    public Vector3 Focus { get; private set; }
    public bool Tracking {get; private set;}
    Camera view;
    void Awake()
    {
        view = GetComponent<Camera>();
        panSpeed=PlayerPrefs.GetFloat("Valley.Pan",panSpeed);
        AudioListener.volume=PlayerPrefs.GetFloat("Valley.Volume",AudioListener.volume);
        if(target) Follow(target.position);
    }

    // One-time focus used at spawn, on request and by the scene builder.
    public void Follow(Vector3 position)
    {
        Focus = position;
        transform.position = position + Vector3.up * .94f - transform.forward * 35;
    }

    void LateUpdate() => Pan(Time.deltaTime);

    void Pan(float dt)
    {
        var k = Keyboard.current;
        var mouse = Mouse.current;
        Vector3 delta=Vector3.zero;
        bool center=false;
        if (k != null)
        {
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0)
                    - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            float z = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0)
                    - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
            delta += new Vector3(x,0,z).normalized * (panSpeed * dt);
            if (k.homeKey.wasPressedThisFrame) view.orthographicSize = 5.5f;
            center=k.spaceKey.wasPressedThisFrame || k.homeKey.wasPressedThisFrame;
        }
        if (mouse != null)
        {
            view.orthographicSize = Mathf.Clamp(view.orthographicSize - mouse.scroll.ReadValue().y * .3f, 3, 25);
            if (mouse.middleButton.isPressed)
            {
                var drag = mouse.delta.ReadValue();
                delta -= new Vector3(drag.x,0,drag.y / -transform.forward.y)
                    * (2 * view.orthographicSize / Mathf.Max(1,view.pixelHeight));
            }
        }
        Move(delta,k!=null && k.fKey.wasPressedThisFrame,center);
    }

    void Move(Vector3 delta,bool toggle,bool center)
    {
        if(toggle) Tracking=!Tracking;
        if(delta.sqrMagnitude>0) Tracking=false;
        var p=target && (Tracking || center) ? target.position : Focus+delta;
        p.x = Mathf.Clamp(p.x,-60,60);
        p.z = Mathf.Clamp(p.z,-60,60);
        Follow(p);
    }
}
