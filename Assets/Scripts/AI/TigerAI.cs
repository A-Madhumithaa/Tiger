using UnityEngine;
using UnityEngine.AI;

namespace TigerRush
{
    /// <summary>
    /// Root AI controller for the escaped 3D Bengal Tiger.
    /// Coordinates NavMeshAgent, roaming state machine, procedural quadruped animation,
    /// civilian physical-contact Game Over check, and Wildlife Rescue Enclosure win detection.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(TigerRoamingSystem))]
    [RequireComponent(typeof(TigerDestinationManager))]
    public class TigerAI : MonoBehaviour
    {
        public static TigerAI Instance { get; private set; }

        [Header("Safety & Rescue Checks")]
        public float CivilianContactDistance = 1.65f;
        public float EnclosureArrivalRadius = 11.5f;

        private NavMeshAgent _agent;
        private TigerRoamingSystem _roaming;
        private TigerDestinationManager _destManager;
        private TigerVisualRig _rig;
        private Transform _officerTransform;
        private float _gaitTime;
        private float _idleLookTime;

        public TigerBehaviorState BehaviorState => _roaming != null ? _roaming.CurrentState : TigerBehaviorState.Walking;
        public Vector3 CurrentVelocity => _agent != null ? _agent.velocity : Vector3.zero;
        public TigerRoamingSystem RoamingSystem => _roaming;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Initialize(Transform officerTransform)
        {
            _officerTransform = officerTransform;
            gameObject.tag = "Tiger";

            _agent = GetComponent<NavMeshAgent>();
            if (_agent == null) _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = 0.72f;
            _agent.height = 1.4f;
            _agent.speed = 5.2f;
            _agent.angularSpeed = 240f;
            _agent.acceleration = 14f;
            _agent.stoppingDistance = 1.8f;
            _agent.autoBraking = true;

            CapsuleCollider col = GetComponent<CapsuleCollider>();
            if (col == null) col = gameObject.AddComponent<CapsuleCollider>();
            col.radius = 0.72f;
            col.height = 1.6f;
            col.center = new Vector3(0f, 0.8f, 0f);
            col.isTrigger = false;

            _rig = GetComponentInChildren<TigerVisualRig>();
            if (_rig == null)
            {
                ProceduralModelFactory.CreateTigerModel(transform);
                _rig = GetComponentInChildren<TigerVisualRig>();
            }

            _destManager = GetComponent<TigerDestinationManager>();
            if (_destManager == null) _destManager = gameObject.AddComponent<TigerDestinationManager>();

            _roaming = GetComponent<TigerRoamingSystem>();
            if (_roaming == null) _roaming = gameObject.AddComponent<TigerRoamingSystem>();

            // Ensure tiger is snapped onto NavMesh before initializing roaming
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 15f, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
            }

            _roaming.Initialize(_agent, _destManager);
        }

        private void Update()
        {
            if (_agent == null || _roaming == null) return;

            bool active = GameManager.Instance == null || GameManager.Instance.IsGameplayActive;
            if (!active)
            {
                if (_agent.isOnNavMesh) _agent.isStopped = true;
                return;
            }

            _roaming.Tick(Time.deltaTime, _officerTransform);
            AnimateQuadruped();
            CheckRescueEnclosureArrival();
        }

        private void AnimateQuadruped()
        {
            if (_rig == null) return;

            float speed = _agent.velocity.magnitude;
            if (BehaviorState == TigerBehaviorState.Resting)
            {
                if (_rig.BodyPivot != null)
                {
                    _rig.BodyPivot.localPosition = Vector3.Lerp(_rig.BodyPivot.localPosition, new Vector3(0f, 0.42f, 0f), Time.deltaTime * 5f);
                }
                if (_rig.HeadPivot != null)
                {
                    _idleLookTime += Time.deltaTime * 1.4f;
                    _rig.HeadPivot.localRotation = Quaternion.Euler(8f, Mathf.Sin(_idleLookTime) * 24f, 0f);
                }
                if (_rig.TailPivot != null)
                {
                    _rig.TailPivot.localRotation = Quaternion.Euler(-20f, Mathf.Sin(Time.time * 2.5f) * 18f, 0f);
                }
                return;
            }

            if (_rig.BodyPivot != null)
            {
                float bob = speed > 0.4f ? Mathf.Abs(Mathf.Sin(_gaitTime * 2f)) * 0.07f : 0f;
                _rig.BodyPivot.localPosition = Vector3.Lerp(_rig.BodyPivot.localPosition, new Vector3(0f, 0.78f + bob, 0f), Time.deltaTime * 10f);
            }

            if (speed < 0.25f)
            {
                _idleLookTime += Time.deltaTime * 2.0f;
                if (_rig.HeadPivot != null)
                {
                    _rig.HeadPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(_idleLookTime) * 20f, 0f);
                }
                ResetLegs();
            }
            else
            {
                float freq = speed > 6.5f ? 13f : 7.5f;
                float amp = speed > 6.5f ? 38f : 24f;
                _gaitTime += Time.deltaTime * freq;

                float phaseA = Mathf.Sin(_gaitTime) * amp;
                float phaseB = Mathf.Sin(_gaitTime + Mathf.PI) * amp;

                if (_rig.FrontLeftLeg != null) _rig.FrontLeftLeg.localRotation = Quaternion.Euler(phaseA, 0f, 0f);
                if (_rig.BackRightLeg != null) _rig.BackRightLeg.localRotation = Quaternion.Euler(phaseA * 0.9f, 0f, 0f);
                if (_rig.FrontRightLeg != null) _rig.FrontRightLeg.localRotation = Quaternion.Euler(phaseB, 0f, 0f);
                if (_rig.BackLeftLeg != null) _rig.BackLeftLeg.localRotation = Quaternion.Euler(phaseB * 0.9f, 0f, 0f);

                if (_rig.HeadPivot != null)
                {
                    _rig.HeadPivot.localRotation = Quaternion.Lerp(_rig.HeadPivot.localRotation, Quaternion.Euler(4f, 0f, 0f), Time.deltaTime * 6f);
                }
            }

            if (_rig.TailPivot != null)
            {
                _rig.TailPivot.localRotation = Quaternion.Euler(-25f, Mathf.Sin(Time.time * 4.5f) * 22f, 0f);
            }
        }

        private void ResetLegs()
        {
            if (_rig.FrontLeftLeg != null) _rig.FrontLeftLeg.localRotation = Quaternion.Lerp(_rig.FrontLeftLeg.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            if (_rig.FrontRightLeg != null) _rig.FrontRightLeg.localRotation = Quaternion.Lerp(_rig.FrontRightLeg.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            if (_rig.BackLeftLeg != null) _rig.BackLeftLeg.localRotation = Quaternion.Lerp(_rig.BackLeftLeg.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            if (_rig.BackRightLeg != null) _rig.BackRightLeg.localRotation = Quaternion.Lerp(_rig.BackRightLeg.localRotation, Quaternion.identity, Time.deltaTime * 8f);
        }

        private void CheckRescueEnclosureArrival()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsGameplayActive) return;

            Vector3 encCenter = LocationManager.Instance != null
                ? LocationManager.Instance.GetRescueEnclosureCenter()
                : new Vector3(-35f, 0f, -172f);

            float dx = transform.position.x - encCenter.x;
            float dz = transform.position.z - encCenter.z;
            if ((dx * dx + dz * dz) <= EnclosureArrivalRadius * EnclosureArrivalRadius)
            {
                GameManager.Instance.TriggerWin("Tiger safely guided into the Wildlife Rescue Enclosure!");
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsGameplayActive) return;

            if (other.CompareTag("RescueEnclosure"))
            {
                GameManager.Instance.TriggerWin("Tiger safely guided into the Wildlife Rescue Enclosure!");
            }
            else if (other.CompareTag("Civilian"))
            {
                GameManager.Instance.TriggerGameOver("A civilian came into direct physical contact with the tiger!");
            }
        }
    }
}
