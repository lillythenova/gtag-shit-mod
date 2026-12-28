using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// 4-node soft-body spine simulation for held and flying turds.
    /// Anchors the center/grip tightly inside the gorilla hand while both ends physically droop,
    /// whip with controller acceleration, stretch on release, and squash/flop on impact.
    /// </summary>
    public class FloppyShitBody : MonoBehaviour
    {
        public bool IsHeld { get; set; } = true;

        private Mesh _runtimeMesh;
        private Vector3[] _baseVerts;
        private Vector3[] _workVerts;
        private float _minZ;
        private float _maxZ;

        // 4 spine nodes along local Z: [0]=back tip, [1]=grip back, [2]=grip front, [3]=front tip
        // Nodes 0 & 3 are free-flopping ends with world-space spring-mass dynamics!
        private Vector3 _prevPos;
        private Vector3 _prevVel;
        private bool _hasPrev;

        private Vector3 _frontDispWorld;
        private Vector3 _frontVelWorld;
        private Vector3 _backDispWorld;
        private Vector3 _backVelWorld;

        private float _squash;
        private float _squashVel;
        private Vector3 _squashAxisLocal = Vector3.up;
        private int _frameCounter;
        private Vector3 _lastAppliedFront;
        private Vector3 _lastAppliedBack;
        private float _lastAppliedSquash;

        public void InitializeFromMesh(Mesh sourceMesh)
        {
            _runtimeMesh = Instantiate(sourceMesh);
            _runtimeMesh.MarkDynamic();
            _baseVerts = _runtimeMesh.vertices;
            _workVerts = new Vector3[_baseVerts.Length];

            _minZ = float.MaxValue;
            _maxZ = float.MinValue;
            for (int i = 0; i < _baseVerts.Length; i++)
            {
                if (_baseVerts[i].z < _minZ) _minZ = _baseVerts[i].z;
                if (_baseVerts[i].z > _maxZ) _maxZ = _baseVerts[i].z;
            }

            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = _runtimeMesh;

            _prevPos = transform.position;
            _hasPrev = true;
        }

        public void TriggerImpactFlop(Vector3 worldNormal, float intensity = 1f)
        {
            if (!RigHelper.IsFinite(worldNormal) || !RigHelper.IsFinite(intensity)) return;
            float flop = ModConfig.Floppiness != null ? ModConfig.Floppiness.Value : 1.1f;
            _squashAxisLocal = transform.InverseTransformDirection(worldNormal).normalized;
            if (_squashAxisLocal.sqrMagnitude < 0.01f) _squashAxisLocal = Vector3.up;

            _squashVel -= 15f * intensity * flop;
            Vector3 lateral = Vector3.ProjectOnPlane(Random.onUnitSphere, worldNormal);
            _frontVelWorld += lateral * (2.4f * intensity * flop);
            _backVelWorld -= lateral * (1.9f * intensity * flop);
        }

        public void ApplyLaunchStretch(Vector3 launchVelocity)
        {
            if (!RigHelper.IsFinite(launchVelocity)) return;
            float speed = launchVelocity.magnitude;
            if (speed < 0.001f) return;
            _squashAxisLocal = Vector3.forward;
            _squashVel += Mathf.Clamp(speed * 0.65f, 1.5f, 8.5f);
            Vector3 lag = -(launchVelocity / speed) * Mathf.Clamp(speed * 0.22f, 0.3f, 2.2f);
            _frontVelWorld += lag;
            _backVelWorld += lag * 0.8f;
        }

        private void LateUpdate()
        {
            if (_runtimeMesh == null || _baseVerts == null) return;

            float dt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.035f);
            float flop = ModConfig.Floppiness != null ? Mathf.Clamp(ModConfig.Floppiness.Value, 0.2f, 2.2f) : 1.1f;

            Vector3 curPos = transform.position;
            if (!RigHelper.IsFinite(curPos)) return;
            Vector3 worldVel = _hasPrev ? (curPos - _prevPos) / dt : Vector3.zero;
            Vector3 worldAccel = _hasPrev ? (worldVel - _prevVel) / dt : Vector3.zero;
            _prevPos = curPos;
            _prevVel = RigHelper.IsFinite(worldVel) ? worldVel : Vector3.zero;
            _hasPrev = true;

            if (!RigHelper.IsFinite(worldAccel)) worldAccel = Vector3.zero;
            worldAccel = Vector3.ClampMagnitude(worldAccel, 40f);

            // Spring parameters tuned to feel like heavy wet clay/sludge (not weightless rubber)
            float stiffness = Mathf.Lerp(175f, 82f, Mathf.Clamp01((flop - 0.2f) / 2.0f));
            float damping = Mathf.Lerp(15.5f, 8.5f, Mathf.Clamp01((flop - 0.2f) / 2.0f));

            Vector3 gravForce = IsHeld ? Physics.gravity * (0.48f * flop) : Vector3.zero;
            Vector3 frontForce = gravForce - worldAccel * (0.34f * flop);
            Vector3 backForce = gravForce * 0.85f - worldAccel * (0.28f * flop);

            // Step front tip spring
            _frontVelWorld += (-stiffness * _frontDispWorld - damping * _frontVelWorld + frontForce) * dt;
            _frontDispWorld += _frontVelWorld * dt;
            float maxBend = 0.068f * flop;
            if (_frontDispWorld.magnitude > maxBend) _frontDispWorld = _frontDispWorld.normalized * maxBend;

            // Step back tip spring
            _backVelWorld += (-stiffness * 1.15f * _backDispWorld - damping * 1.08f * _backVelWorld + backForce) * dt;
            _backDispWorld += _backVelWorld * dt;
            if (_backDispWorld.magnitude > maxBend * 0.9f) _backDispWorld = _backDispWorld.normalized * (maxBend * 0.9f);

            // Step squash-and-stretch spring
            _squashVel += (-210f * _squash - 14f * _squashVel) * dt;
            _squash = Mathf.Clamp(_squash + _squashVel * dt, -0.44f, 0.44f);

            Vector3 frontLocal = transform.InverseTransformVector(_frontDispWorld);
            Vector3 backLocal = transform.InverseTransformVector(_backDispWorld);
            if (!RigHelper.IsFinite(frontLocal) || !RigHelper.IsFinite(backLocal) || !RigHelper.IsFinite(_squash))
            {
                _frontDispWorld = Vector3.zero;
                _frontVelWorld = Vector3.zero;
                _backDispWorld = Vector3.zero;
                _backVelWorld = Vector3.zero;
                _squash = 0f;
                _squashVel = 0f;
                return;
            }

            // Skip mesh upload entirely if deformation barely changed since last frame (huge CPU win!)
            if ((frontLocal - _lastAppliedFront).sqrMagnitude < 1.5e-7f
                && (backLocal - _lastAppliedBack).sqrMagnitude < 1.5e-7f
                && Mathf.Abs(_squash - _lastAppliedSquash) < 0.0015f)
            {
                return;
            }
            _lastAppliedFront = frontLocal;
            _lastAppliedBack = backLocal;
            _lastAppliedSquash = _squash;

            float halfLen = Mathf.Max(0.01f, (_maxZ - _minZ) * 0.5f);
            float midZ = (_minZ + _maxZ) * 0.5f;

            float stretchAxis = 1f + _squash;
            float perpScale = 1f / Mathf.Sqrt(Mathf.Max(0.45f, stretchAxis));

            for (int i = 0; i < _baseVerts.Length; i++)
            {
                Vector3 v = _baseVerts[i];
                float u = Mathf.Clamp((v.z - midZ) / halfLen, -1f, 1f);
                Vector3 bent = v;

                if (u > 0f)
                {
                    float w = u * u;
                    bent += frontLocal * w;
                    bent.z -= frontLocal.sqrMagnitude * 1.8f * w;
                }
                else
                {
                    float w = u * u;
                    bent += backLocal * w;
                    bent.z += backLocal.sqrMagnitude * 1.8f * w;
                }

                if (Mathf.Abs(_squash) > 0.003f)
                {
                    float proj = Vector3.Dot(bent, _squashAxisLocal);
                    Vector3 along = _squashAxisLocal * proj;
                    Vector3 perp = bent - along;
                    bent = along * stretchAxis + perp * perpScale;
                }

                _workVerts[i] = bent;
            }

            _runtimeMesh.vertices = _workVerts;
            if ((++_frameCounter & 1) == 0)
            {
                _runtimeMesh.RecalculateNormals();
            }
        }

        private void OnDestroy()
        {
            if (_runtimeMesh != null) Destroy(_runtimeMesh);
        }
    }
}
