using System.Collections.Generic;
using UnityEngine;

public class CheckPointCamera : MonoBehaviour, IInjectable<IGameFlowEvents>, IInjectable<ICameraRig>
{
    [SerializeField] private float halfWidthXPos;
    [SerializeField] private bool firstCheckpoint;
    private HalfWidth halfWidth;
    private bool inactive = false;
    private IGameFlowEvents flow;
    private ICameraRig cameraRig;

    public void Inject(ICameraRig service) => cameraRig = service;

    // called by the level spawner right after this checkpoint is created
    public void Inject(IGameFlowEvents service)
    {
        if (flow != null) flow.Respawned -= OnReplay;
        flow = service;
        flow.Respawned += OnReplay;
    }

    private void OnDestroy()
    {
        if (flow != null) flow.Respawned -= OnReplay;
    }

    private void Start()
    {
        halfWidth = GetComponentInChildren<HalfWidth>();
        halfWidth.SetXPos(halfWidthXPos);
    }
    private void OnTriggerEnter2D(Collider2D collider)
    {
        if (inactive) return;
        if (!collider.CompareTag("Player")) return;
        if (firstCheckpoint) cameraRig.StartFollowing();
        float rightOffset = halfWidth.transform.position.x - transform.position.x;
        float leftOffset = -rightOffset;

        cameraRig.SetBounds(transform.position, leftOffset, rightOffset);

        inactive = true;
    }
    public void OnReplay() => inactive = false;

}