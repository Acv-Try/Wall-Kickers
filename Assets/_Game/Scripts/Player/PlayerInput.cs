using System;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.EventSystems;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
/// <summary>Reads touches and passes them to the player controller.</summary>
public class PlayerInput : MonoBehaviour, IInjectable<IGameFlowEvents>, IInjectable<IGameFlowReports>
{
    bool firstClick = true;

    private IJumpInput playerController;
    private IGameFlowEvents flow;
    private IGameFlowReports flowReports;

    public void Inject(IGameFlowEvents service) => flow = service;
    public void Inject(IGameFlowReports service) => flowReports = service;

    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    private void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }
    private void Start()
    {
        playerController = gameObject.GetComponent<IJumpInput>();
    }
    private void Update()
    {
        if (flow != null && flow.Phase == GamePhase.Paused) return;
        // For Testing
        //if (Input.GetMouseButtonDown(0))
        //{
        //    if (firstClick == true)
        //    {
        //        firstClick = false;
        //        //OnFirstTouch?.Invoke();
        //        flowReports?.ReportFirstTouch();
        //    }
        //    //OnTouchBegan?.Invoke();
        //    playerController.HandleTouchBegan();
        //}
        //if (Input.GetMouseButton(0))
        //{
        //    playerController.HandleTouchHeld();
        //    //OnTouchHeld?.Invoke();
        //}
        //End
        if (Touch.activeTouches.Count == 0) return;

        var touch = Touch.activeTouches[0];

        if (EventSystem.current.IsPointerOverGameObject(touch.touchId)) return;

        if (touch.phase == TouchPhase.Began)
        {
            if (firstClick == true)
            {
                firstClick = false;
                flowReports?.ReportFirstTouch();
            }
            //OnTouchBegan?.Invoke();
            playerController.HandleTouchBegan();
        }

        if (touch.phase == TouchPhase.Stationary || touch.phase == TouchPhase.Moved)
            playerController.HandleTouchHeld();

    }
}