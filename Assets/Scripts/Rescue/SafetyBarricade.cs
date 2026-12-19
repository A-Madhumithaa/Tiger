using System.Collections.Generic;
using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Emergency safety barricade deployed by the Officer (Key 2).
    /// Restricts civilian access toward dangerous zones without trapping or blocking the Tiger.
    /// </summary>
    public class SafetyBarricade : MonoBehaviour
    {
        public float CivilianBlockRadius = 4.8f;

        private float _checkTimer;

        public void InitializeVisuals()
        {
            gameObject.tag = "Barricade";

            Material frameMat = ProceduralModelFactory.GetMaterial(new Color(0.92f, 0.72f, 0.10f), 0.2f, 0.4f);
            Material stripeMat = ProceduralModelFactory.GetMaterial(new Color(0.14f, 0.14f, 0.16f));

            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, transform, "TopRail", new Vector3(0f, 1.05f, 0f), new Vector3(4.2f, 0.35f, 0.28f), frameMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, transform, "MidRail", new Vector3(0f, 0.55f, 0f), new Vector3(4.2f, 0.22f, 0.24f), stripeMat);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, transform, "LegL", new Vector3(-1.8f, 0.55f, 0f), new Vector3(0.24f, 1.1f, 0.65f), stripeMat);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, transform, "LegR", new Vector3(1.8f, 0.55f, 0f), new Vector3(0.24f, 1.1f, 0.65f), stripeMat);

            // Allow the Tiger to pass unimpeded so barricades never trap wildlife
            Collider barCol = GetComponentInChildren<Collider>();
            if (barCol != null && TigerAI.Instance != null)
            {
                Collider tigerCol = TigerAI.Instance.GetComponent<Collider>();
                if (tigerCol != null)
                {
                    Physics.IgnoreCollision(barCol, tigerCol, true);
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            _checkTimer += Time.deltaTime;
            if (_checkTimer < 0.35f) return;
            _checkTimer = 0f;

            if (HumanProximityDetector.Instance == null) return;
            IReadOnlyList<NPCController> civs = HumanProximityDetector.Instance.AllCivilians;
            Vector3 tigerPos = TigerAI.Instance != null ? TigerAI.Instance.transform.position : transform.position;

            for (int i = 0; i < civs.Count; i++)
            {
                NPCController npc = civs[i];
                if (npc == null || npc.IsSafe) continue;

                float dist = Vector3.Distance(npc.transform.position, transform.position);
                if (dist <= CivilianBlockRadius)
                {
                    // Redirect approaching civilian safely away toward nearest SafeZone
                    npc.ReceiveEvacuationAlert(tigerPos);
                }
            }
        }
    }
}
