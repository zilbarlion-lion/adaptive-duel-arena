using AdaptiveDuelArena.Core;
using UnityEngine;

namespace AdaptiveDuelArena.Arena
{
    /// <summary>
    /// Smoothly follows the player across the large arena using SmoothDamp while
    /// clamping the camera viewport cleanly inside the active arena boundaries.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [Header("Follow Settings")]
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.16f;
        [SerializeField] private float mouseLookAheadStrength = 0.10f;
        [SerializeField] private float maxLookAheadDistance = 2.2f;
        [SerializeField] private float boundsPadding = 1.6f;

        private Camera _camera;
        private Rect _arenaBounds;
        private bool _hasBounds;
        private Vector3 _velocity;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
        }

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
            if (target != null)
            {
                Vector3 snap = ClampToBounds(new Vector3(target.position.x, target.position.y, transform.position.z));
                transform.position = snap;
                _velocity = Vector3.zero;
            }
        }

        public void SetArenaBounds(Rect bounds)
        {
            _arenaBounds = bounds;
            _hasBounds = true;
        }

        // Triggers a subtle, decaying screen shake on combat hits.
        public void TriggerShake(float intensity = 0.22f, float duration = 0.14f)
        {
            if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeDuration = Mathf.Max(0.05f, duration);
                _shakeTimer = _shakeDuration;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = new Vector3(target.position.x, target.position.y, transform.position.z);
            desired += ComputeMouseLookAhead();
            desired = ClampToBounds(desired);

            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);
            transform.position = smoothed + ComputeShakeOffset();
        }

        private Vector3 ComputeShakeOffset()
        {
            if (_shakeTimer <= 0f) return Vector3.zero;

            _shakeTimer = Mathf.Max(0f, _shakeTimer - Time.deltaTime);
            float strength = (_shakeTimer / Mathf.Max(0.01f, _shakeDuration)) * _shakeIntensity;
            Vector2 jitter = Random.insideUnitCircle * strength;
            return new Vector3(jitter.x, jitter.y, 0f);
        }

        // Subtle aim look-ahead makes scanning a large arena feel natural.
        private Vector3 ComputeMouseLookAhead()
        {
            if (_camera == null || mouseLookAheadStrength <= 0f) return Vector3.zero;

            Vector2 mouseScreen = InputBridge.GetMouseScreenPosition();
            Vector3 mouseWorld = _camera.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, Mathf.Abs(transform.position.z)));
            Vector2 offset = (Vector2)(mouseWorld - target.position) * mouseLookAheadStrength;
            if (offset.magnitude > maxLookAheadDistance)
            {
                offset = offset.normalized * maxLookAheadDistance;
            }
            return new Vector3(offset.x, offset.y, 0f);
        }

        // Keeps the camera viewport inside the arena perimeter walls.
        private Vector3 ClampToBounds(Vector3 pos)
        {
            if (!_hasBounds || _camera == null) return pos;

            float halfH = _camera.orthographicSize;
            float halfW = halfH * _camera.aspect;

            float minX = _arenaBounds.xMin - boundsPadding + halfW;
            float maxX = _arenaBounds.xMax + boundsPadding - halfW;
            float minY = _arenaBounds.yMin - boundsPadding + halfH;
            float maxY = _arenaBounds.yMax + boundsPadding - halfH;

            pos.x = minX > maxX ? _arenaBounds.center.x : Mathf.Clamp(pos.x, minX, maxX);
            pos.y = minY > maxY ? _arenaBounds.center.y : Mathf.Clamp(pos.y, minY, maxY);
            return pos;
        }
    }
}
