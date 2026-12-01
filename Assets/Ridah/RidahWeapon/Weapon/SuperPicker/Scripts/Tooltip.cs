using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Tooltip : MonoBehaviour
{
    public GameObject tooptipText;
    public GameObject cursorDefault;
    public GameObject cursorHand;
    public GameObject handGrabbed;
    public GameObject cursorFinger;
    public GameObject fingerGrabbed;

    private Camera cameraFPS;
    private SuperEnginal superEnginal;
    private Outline outlinedObject;
    private GameObject target;
    void Start() {
        superEnginal = GetComponent<SuperEnginal>();
        cameraFPS = GetComponent<SuperEnginal>().cameraFPS;
    }

    private void OnDisable()
    {
        TooltipCleanUp();
    }

    void Update() {
        if (superEnginal.target != null && superEnginal.target.gameObject.activeInHierarchy) {
            TooltipCleanUp();
            cursorDefault.GetComponent<CanvasGroup>().alpha =0;
            SuperProp sp = superEnginal.target.GetComponent<SuperProp>();
            if (sp != null ) {
                if (sp.outline&&superEnginal.target.GetComponent<Outline>()) {
                    Outline OutLine = superEnginal.target.GetComponent<Outline>();
                    OutLine.OutlineColor = sp.holdColor;
                    OutLine.enabled = true;
                    outlinedObject = OutLine;
                }
            }
            if (superEnginal.target.tag != "Clicker")
            {
                handGrabbed.GetComponent<CanvasGroup>().alpha = 1;
                handGrabbed.SetActive(true);
            }
            else fingerGrabbed.GetComponent<CanvasGroup>().alpha = 1;
        } else
        {
            TooltipCleanUp();
            RaycastHit hit;
            if (Physics.Raycast(cameraFPS.transform.position, cameraFPS.transform.forward, out hit, superEnginal.maxScaleDistance,superEnginal.raycastMask))
            {
                if (1<<hit.transform.gameObject.layer == LayerMask.GetMask(superEnginal.targetMask[0]))
                {
                    target = hit.transform.gameObject;
                    SuperProp sp = target.GetComponent<SuperProp>();
                    if (sp != null)//change!!!!!!
                    {
                        Outline OutLine = target.GetComponent<Outline>();
                        if (sp.outline && OutLine != null)
                        {
                            OutLine.OutlineColor = sp.pointedColor;
                            OutLine.enabled = true;
                            outlinedObject = OutLine;
                        }
                        cursorDefault.GetComponent<CanvasGroup>().alpha = 0;
                        tooptipText.GetComponent<Text>().text = sp.objectName;
                        tooptipText.GetComponent<CanvasGroup>().alpha = 1;
                        if (target.tag != "Clicker")
                            cursorHand.GetComponent<CanvasGroup>().alpha = 1;
                        else cursorFinger.GetComponent<CanvasGroup>().alpha = 1;

                    }
                }
            }
        }
    }
    void TooltipCleanUp()
    {
        if (outlinedObject != null)
        {
            outlinedObject.enabled = false;
            outlinedObject = null;
        }
        if (tooptipText != null) tooptipText.GetComponent<CanvasGroup>().alpha = 0;
        if (cursorDefault != null) cursorDefault.GetComponent<CanvasGroup>().alpha = 1;
        if (cursorHand != null) cursorHand.GetComponent<CanvasGroup>().alpha = 0;
        if (handGrabbed != null)
        {
            handGrabbed.GetComponent<CanvasGroup>().alpha = 0;
            handGrabbed.SetActive(false);
        }
        if (cursorFinger != null) cursorFinger.GetComponent<CanvasGroup>().alpha = 0;
        if (fingerGrabbed != null) fingerGrabbed.GetComponent<CanvasGroup>().alpha = 0;
        target = null;
    }
}
