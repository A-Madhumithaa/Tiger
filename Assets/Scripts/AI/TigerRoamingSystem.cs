using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TigerRush
{
    public enum TigerBehaviorState
    {
        Walking,
        Running,
        Resting,
        Alert,
        GuidedToEnclosure
    }

    /// <summary>
    /// Controls independent state transitions, speed modulation by surrounding zone,
    /// warning-light/officer reactions, and movement trail recording for the Tiger.
    /// </summary>
    public class TigerRoamingSystem : MonoBehaviour
    {
        [Header("Speeds")]
        public float WalkSpeed = 4.6f;
        public float RunSpeed = 8.8f;
        public float GuidedSpeed = 7.6f;

        [Header("Timing")]
        public float MinRestDuration = 2.2f;
        public float MaxRestDuration = 5.0f;
        public float AlertDuration = 1.2f;
        public float DestinationTimeout = 22f;

        [Header("Trail Recording")]
        public float TrailSampleDistance = 3.5f;
        public int MaxTrailPoints = 220;

        public TigerBehaviorState CurrentState { get; private set; } = TigerBehaviorState.Walking;
        public CityLocation CurrentTargetLocation { get; private set; }
        public Vector3 CurrentDestination { get; private set; }
        public IReadOnlyList<Vector3> MovementTrail => _trailPoints;

        private readonly List<Vector3> _trailPoints = new List<Vector3>();
        private NavMeshAgent _agent;
        private TigerDestinationManager _destManager;
        private float _stateTimer;
        private float _travelTimer;
        private float _reactCooldown;
        private Vector3 _lastTrailPos;

        public void Initialize(NavMeshAgent agent, TigerDestinationManager destManager)
        {
            _agent = agent;
            _destManager = destManager;
            _trailPoints.Clear();
            _lastTrailPos = transform.position;
            _trailPoints.Add(transform.position);
            PickNextAutonomousDestination();
        }

        public void Tick(float deltaTime, Transform officerTransform)
        {
            if (_agent == null || !_agent.isOnNavMesh) return;

            if (_reactCooldown > 0f) _reactCooldown -= deltaTime;

            RecordTrailPoint();
            CheckEnvironmentalDisturbances(officerTransform);

            switch (CurrentState)
            {
                case TigerBehaviorState.Resting:
                    _agent.isStopped = true;
                    _stateTimer -= deltaTime;
                    if (_stateTimer <= 0f)
                    {
                        _agent.isStopped = false;
                        PickNextAutonomousDestination();
                    }
                    break;

                case TigerBehaviorState.Alert:
                    _agent.isStopped = true;
                    _stateTimer -= deltaTime;
                    if (_stateTimer <= 0f)
                    {
                        _agent.isStopped = false;
                        CurrentState = TigerBehaviorState.Running;
                        _agent.speed = RunSpeed;
                    }
                    break;

                case TigerBehaviorState.Walking:
                case TigerBehaviorState.Running:
                case TigerBehaviorState.GuidedToEnclosure:
                    _agent.isStopped = false;
                    _travelTimer += deltaTime;

                    if (!_agent.pathPending && _agent.remainingDistance <= Mathf.Max(_agent.stoppingDistance, 2.2f))
                    {
                        OnArrivedAtDestination();
                    }
                    else if (_travelTimer > DestinationTimeout || _agent.pathStatus == NavMeshPathStatus.PathInvalid)
                    {
                        PickNextAutonomousDestination();
                    }
                    break;
            }
        }

        private void OnArrivedAtDestination()
        {
            // Check surrounding zone to adapt roaming behavior
            CityLocation loc = LocationManager.Instance != null
                ? LocationManager.Instance.GetLocationAtPosition(transform.position, true)
                : null;

            bool isQuietZone = loc != null && (loc.Zone == CityZoneType.Nature || loc.Id == "public_park");
            float restChance = isQuietZone ? 0.55f : 0.20f;

            if (Random.value < restChance)
            {
                CurrentState = TigerBehaviorState.Resting;
                _stateTimer = Random.Range(MinRestDuration, MaxRestDuration);
                _agent.isStopped = true;
            }
            else
            {
                PickNextAutonomousDestination();
            }
        }

        public void PickNextAutonomousDestination()
        {
            if (_destManager == null) return;

            if (_destManager.TryPickRandomCityDestination(transform.position, out Vector3 target, out CityLocation chosenLoc))
            {
                CurrentDestination = target;
                CurrentTargetLocation = chosenLoc;
                _travelTimer = 0f;

                // Run across urban zones, walk in nature/park zones
                bool preferRun = chosenLoc != null && (chosenLoc.Zone == CityZoneType.Urban || Random.value < 0.45f);
                CurrentState = preferRun ? TigerBehaviorState.Running : TigerBehaviorState.Walking;
                _agent.speed = preferRun ? RunSpeed : WalkSpeed;
                _agent.SetDestination(target);
            }
        }

        private void CheckEnvironmentalDisturbances(Transform officerTransform)
        {
            if (_reactCooldown > 0f || _destManager == null) return;

            // 1. React to Warning Light Beacons (player rescue tool #1)
            WarningLightBeacon nearestLight = RescueToolsController.Instance != null
                ? RescueToolsController.Instance.GetNearestActiveWarningLight(transform.position, 19f)
                : null;

            if (nearestLight != null)
            {
                if (_destManager.TryPickGuidedDestination(transform.position, nearestLight.transform.position, out Vector3 guidedTarget))
                {
                    ApplyGuidedMove(guidedTarget);
                    _reactCooldown = 2.4f;
                    return;
                }
            }

            // 2. React if Officer approaches closely (gentle herding)
            if (officerTransform != null)
            {
                float distToOfficer = Vector3.Distance(transform.position, officerTransform.position);
                if (distToOfficer < 11f)
                {
                    if (_destManager.TryPickGuidedDestination(transform.position, officerTransform.position, out Vector3 evadeTarget))
                    {
                        ApplyGuidedMove(evadeTarget);
                        _reactCooldown = 2.8f;
                        return;
                    }
                }
            }

            // 3. React when entering dense civilian areas: become alert & pick up pace
            if (HumanProximityDetector.Instance != null &&
                HumanProximityDetector.Instance.CiviliansNearTigerCount >= 2 &&
                CurrentState == TigerBehaviorState.Walking)
            {
                CurrentState = TigerBehaviorState.Alert;
                _stateTimer = AlertDuration * 0.65f;
                RuntimeAudioSynthesizer.Instance?.PlaySfx("tiger_call", 0.32f);
                _reactCooldown = 6f;
            }
        }

        private void ApplyGuidedMove(Vector3 target)
        {
            CurrentDestination = target;
            CurrentState = TigerBehaviorState.GuidedToEnclosure;
            _agent.isStopped = false;
            _agent.speed = GuidedSpeed;
            _agent.SetDestination(target);
            _travelTimer = 0f;
            RuntimeAudioSynthesizer.Instance?.PlaySfx("tiger_call", 0.25f);
        }

        private void RecordTrailPoint()
        {
            if (Vector3.Distance(transform.position, _lastTrailPos) >= TrailSampleDistance)
            {
                _lastTrailPos = transform.position;
                _trailPoints.Add(_lastTrailPos);
                if (_trailPoints.Count > MaxTrailPoints)
                {
                    _trailPoints.RemoveAt(0);
                }
            }
        }
    }
}
