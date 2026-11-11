using UnityEngine;

// Only the visual faces the camera; the original player root keeps movement and collision orientation.
[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class BbangBillboard : MonoBehaviour
{
    [SerializeField] private Transform facingRoot;
    [SerializeField] private float rightFacingYaw = -45f;
    private SpriteRenderer _sprite;
    private Camera _camera;

    public void Configure(Transform root, float yaw = -45f)
    {
        facingRoot = root;
        rightFacingYaw = yaw;
    }

    private void Awake() => _sprite = GetComponent<SpriteRenderer>();

    private void LateUpdate()
    {
        if (_camera == null) _camera = Camera.main;
        if (_camera != null) transform.rotation = _camera.transform.rotation;
        if (_sprite == null) _sprite = GetComponent<SpriteRenderer>();
        if (_sprite != null && facingRoot != null)
        {
            Vector3 rightFacing = Quaternion.Euler(0f, rightFacingYaw, 0f) * Vector3.forward;
            _sprite.flipX = Vector3.Dot(facingRoot.forward, rightFacing) < 0f;
        }
    }
}
