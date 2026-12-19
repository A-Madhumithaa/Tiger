using UnityEngine;
using UnityEngine.AI;

namespace TigerRush
{
    public enum CivilianState
    {
        Patrolling,
        InDanger,
        Evacuating,
        Safe
    }

    /// <summary>
    /// Controls an individual Chennai civilian (Student, Teacher, CollegeStudent,
    /// Resident, Pedestrian, Shopkeeper, or HospitalStaff).
    /// Handles natural roaming, danger reaction, evacuation routing, and safe-zone arrival.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCController : MonoBehaviour
    {
        [Header("Profile")]
        public CivilianRole Role = CivilianRole.Pedestrian;
        public string HomeLocationId;

        [Header("Movement")]
        public float PatrolSpeed = 2.1f;
        public float EvacuateSpeed = 4.6f;
        public float PatrolRadius = 11f;
        public float DangerDetectRadius = 26f;

        public CivilianState CurrentState { get; private set; } = CivilianState.Patrolling;
        public bool IsInDanger => CurrentState == CivilianState.InDanger || CurrentState == CivilianState.Evacuating;
        public bool IsSafe => CurrentState == CivilianState.Safe;

        private NavMeshAgent _agent;
        private HumanoidVisualRig _rig;
        private Vector3 _homeAnchor;
        private SafeZonePoint _assignedSafeZone;
        private float _patrolWaitTimer;
        private float _animTime;
        private bool _countedSafe;

        public void Initialize(CivilianRole role, Vector3 homeAnchor, string homeLocId)
        {
            Role = role;
            HomeLocationId = homeLocId;
            _homeAnchor = homeAnchor;
            gameObject.tag = "Civilian";

            _agent = GetComponent<NavMeshAgent>();
            if (_agent == null) _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = 0.38f;
            _agent.height = 1.75f;
            _agent.speed = PatrolSpeed;
            _agent.angularSpeed = 220f;
            _agent.acceleration = 10f;
            _agent.stoppingDistance = 1.0f;

            CapsuleCollider col = GetComponent<CapsuleCollider>();
            if (col == null) col = gameObject.AddComponent<CapsuleCollider>();
            col.radius = 0.40f;
            col.height = 1.75f;
            col.center = new Vector3(0f, 0.88f, 0f);
            col.isTrigger = true;

            _rig = GetComponentInChildren<HumanoidVisualRig>();
            if (_rig == null)
            {
                ProceduralModelFactory.CreateCivilianModel(transform, role);
                _rig = GetComponentInChildren<HumanoidVisualRig>();
            }

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
            }

            PickNextPatrolPoint();
        }

        private void Update()
        {
            if (_agent == null || !_agent.isOnNavMesh) return;

            bool active = GameManager.Instance == null || GameManager.Instance.IsGameplayActive;
            if (!active)
            {
                _agent.isStopped = true;
                return;
            }

            CheckAutomaticTigerReaction();

            switch (CurrentState)
            {
                case CivilianState.Patrolling:
                    _agent.isStopped = false;
                    _agent.speed = PatrolSpeed;
                    if (!_agent.pathPending && _agent.remainingDistance <= 1.2f)
                    {
                        _patrolWaitTimer -= Time.deltaTime;
                        if (_patrolWaitTimer <= 0f)
                        {
                            PickNextPatrolPoint();
                        }
                    }
                    break;

                case CivilianState.InDanger:
                case CivilianState.Evacuating:
                    _agent.isStopped = false;
                    _agent.speed = EvacuateSpeed;
                    UpdateEvacuation();
                    break;

                case CivilianState.Safe:
                    _agent.isStopped = true;
                    break;
            }

            AnimateCivilian(_agent.velocity.magnitude);
        }

        private void CheckAutomaticTigerReaction()
        {
            if (CurrentState == CivilianState.Safe || TigerAI.Instance == null) return;

            Vector3 tigerPos = TigerAI.Instance.transform.position;
            float dist = Vector3.Distance(transform.position, tigerPos);

            if (dist <= DangerDetectRadius)
            {
                if (CurrentState == CivilianState.Patrolling)
                {
                    CurrentState = CivilianState.InDanger;
                    BeginEvacuationTowardSafeZone(tigerPos);
                }
            }
            else if (CurrentState == CivilianState.InDanger && dist > DangerDetectRadius * 1.45f)
            {
                // Keep evacuating once alerted if safe zone is already assigned
                CurrentState = CivilianState.Evacuating;
            }
        }

        /// <summary>
        /// Triggered by EvacuationManager (key 3) or nearby tiger proximity.
        /// </summary>
        public void ReceiveEvacuationAlert(Vector3 threatPosition)
        {
            if (CurrentState == CivilianState.Safe) return;
            CurrentState = CivilianState.Evacuating;
            BeginEvacuationTowardSafeZone(threatPosition);
        }

        private void BeginEvacuationTowardSafeZone(Vector3 threatPos)
        {
            if (SafeZoneManager.Instance != null)
            {
                _assignedSafeZone = SafeZoneManager.Instance.GetNearestSafeZone(transform.position, threatPos);
            }

            if (_assignedSafeZone != null && _agent.isOnNavMesh)
            {
                Vector2 jitter = Random.insideUnitCircle * 2.2f;
                Vector3 dest = _assignedSafeZone.transform.position + new Vector3(jitter.x, 0f, jitter.y);
                if (NavMesh.SamplePosition(dest, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(hit.position);
                }
            }
            else if (_agent.isOnNavMesh)
            {
                // Fallback: flee directly away from tiger
                Vector3 fleeDir = (transform.position - threatPos);
                fleeDir.y = 0f;
                if (fleeDir.sqrMagnitude < 0.01f) fleeDir = Vector3.forward;
                Vector3 fleeTarget = transform.position + fleeDir.normalized * 25f;
                if (NavMesh.SamplePosition(fleeTarget, out NavMeshHit hit, 10f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(hit.position);
                }
            }
        }

        private void UpdateEvacuation()
        {
            if (_assignedSafeZone != null && _assignedSafeZone.Contains(transform.position))
            {
                MarkSafe();
                return;
            }

            if (SafeZoneManager.Instance != null)
            {
                for (int i = 0; i < SafeZoneManager.Instance.SafeZones.Count; i++)
                {
                    if (SafeZoneManager.Instance.SafeZones[i].Contains(transform.position))
                    {
                        MarkSafe();
                        return;
                    }
                }
            }

            if (!_agent.pathPending && _agent.remainingDistance <= 1.5f && _assignedSafeZone != null)
            {
                if (_assignedSafeZone.Contains(transform.position))
                {
                    MarkSafe();
                }
                else if (TigerAI.Instance != null)
                {
                    BeginEvacuationTowardSafeZone(TigerAI.Instance.transform.position);
                }
            }
        }

        private void MarkSafe()
        {
            if (_countedSafe) return;
            _countedSafe = true;
            CurrentState = CivilianState.Safe;
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
            }
            EvacuationManager.Instance?.NotifyCivilianEvacuated(this);
            PanicManager.Instance?.RegisterCivilianEvacuated();
        }

        private void PickNextPatrolPoint()
        {
            if (_agent == null || !_agent.isOnNavMesh) return;
            _patrolWaitTimer = Random.Range(1.0f, 3.5f);

            for (int i = 0; i < 4; i++)
            {
                Vector2 rnd = Random.insideUnitCircle * PatrolRadius;
                Vector3 raw = _homeAnchor + new Vector3(rnd.x, 0f, rnd.y);
                if (NavMesh.SamplePosition(raw, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(hit.position);
                    return;
                }
            }
        }

        private void AnimateCivilian(float speed)
        {
            if (_rig == null) return;
            if (speed < 0.15f)
            {
                if (_rig.LeftLeg != null) _rig.LeftLeg.localRotation = Quaternion.identity;
                if (_rig.RightLeg != null) _rig.RightLeg.localRotation = Quaternion.identity;
                if (_rig.LeftArm != null) _rig.LeftArm.localRotation = Quaternion.identity;
                if (_rig.RightArm != null) _rig.RightArm.localRotation = Quaternion.identity;
                return;
            }

            float freq = CurrentState == CivilianState.Patrolling ? 6.5f : 11f;
            float amp = CurrentState == CivilianState.Patrolling ? 20f : 34f;
            _animTime += Time.deltaTime * freq;
            float swing = Mathf.Sin(_animTime) * amp;

            if (_rig.LeftLeg != null) _rig.LeftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (_rig.RightLeg != null) _rig.RightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (_rig.LeftArm != null) _rig.LeftArm.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, 0f);
            if (_rig.RightArm != null) _rig.RightArm.localRotation = Quaternion.Euler(swing * 0.8f, 0f, 0f);
        }
    }
}
