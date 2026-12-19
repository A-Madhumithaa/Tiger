using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace TigerRush
{
    /// <summary>
    /// Role archetypes for Chennai civilian NPCs.
    /// </summary>
    public enum CivilianRole
    {
        Student,
        Teacher,
        CollegeStudent,
        Resident,
        Pedestrian,
        Shopkeeper,
        HospitalStaff
    }

    /// <summary>
    /// Holds articulated rig transforms for animating the 3D Tiger procedurally.
    /// </summary>
    public class TigerVisualRig : MonoBehaviour
    {
        public Transform BodyPivot;
        public Transform HeadPivot;
        public Transform TailPivot;
        public Transform FrontLeftLeg;
        public Transform FrontRightLeg;
        public Transform BackLeftLeg;
        public Transform BackRightLeg;
    }

    /// <summary>
    /// Holds articulated rig transforms for animating humanoid characters (Officer & Civilians).
    /// </summary>
    public class HumanoidVisualRig : MonoBehaviour
    {
        public Transform Torso;
        public Transform Head;
        public Transform LeftArm;
        public Transform RightArm;
        public Transform LeftLeg;
        public Transform RightLeg;
    }

    /// <summary>
    /// Holds visual references for the surveillance drone.
    /// </summary>
    public class DroneVisualRig : MonoBehaviour
    {
        public Transform[] Rotors;
        public GameObject ScanCone;
        public Light ScanSpotlight;
        public Renderer StatusLedRenderer;
    }

    /// <summary>
    /// Shared procedural 3D model builder and material cache.
    /// Produces clean, clearly distinguishable models with proper colliders and LODs.
    /// </summary>
    public static class ProceduralModelFactory
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static Shader _standardShader;

        public static void ClearMaterialCache()
        {
            MaterialCache.Clear();
        }

        public static Material GetMaterial(Color color, float metallic = 0f, float smoothness = 0.35f, Color? emission = null, bool transparent = false)
        {
            string key = $"{color.r:F2}_{color.g:F2}_{color.b:F2}_{color.a:F2}_{metallic:F2}_{smoothness:F2}_{(emission.HasValue ? emission.Value.ToString() : "none")}_{transparent}";
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            if (_standardShader == null)
            {
                _standardShader = Shader.Find("Standard");
                if (_standardShader == null) _standardShader = Shader.Find("Diffuse");
            }

            Material mat = new Material(_standardShader);
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            if (transparent)
            {
                mat.SetFloat("_Mode", 3);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
            }

            MaterialCache[key] = mat;
            return mat;
        }

        public static GameObject CreatePart(
            PrimitiveType primitive,
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 localScale,
            Material material,
            bool keepCollider = false,
            Vector3? localEuler = null)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (localEuler.HasValue)
            {
                go.transform.localEulerAngles = localEuler.Value;
            }

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && material != null)
            {
                rend.sharedMaterial = material;
            }

            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }

            return go;
        }

        /// <summary>
        /// Builds an articulated 3D Bengal Tiger GameObject with stripes, head, ears, and animated limbs.
        /// </summary>
        public static GameObject CreateTigerModel(Transform parent)
        {
            GameObject root = new GameObject("TigerVisual");
            root.transform.SetParent(parent, false);

            TigerVisualRig rig = root.AddComponent<TigerVisualRig>();

            Material coatMat = GetMaterial(new Color(0.92f, 0.48f, 0.10f), 0f, 0.25f);
            Material bellyMat = GetMaterial(new Color(0.96f, 0.90f, 0.80f), 0f, 0.2f);
            Material stripeMat = GetMaterial(new Color(0.11f, 0.09f, 0.08f), 0f, 0.2f);
            Material eyeMat = GetMaterial(new Color(1f, 0.82f, 0.2f), 0f, 0.8f, new Color(0.4f, 0.3f, 0f));

            GameObject bodyPivot = new GameObject("BodyPivot");
            bodyPivot.transform.SetParent(root.transform, false);
            bodyPivot.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            rig.BodyPivot = bodyPivot.transform;

            // Muscular torso & chest
            CreatePart(PrimitiveType.Capsule, bodyPivot.transform, "Torso", Vector3.zero, new Vector3(0.76f, 0.95f, 0.72f), coatMat, false, new Vector3(90f, 0f, 0f));
            CreatePart(PrimitiveType.Sphere, bodyPivot.transform, "Chest", new Vector3(0f, 0.04f, 0.55f), new Vector3(0.80f, 0.74f, 0.72f), coatMat);
            CreatePart(PrimitiveType.Capsule, bodyPivot.transform, "Belly", new Vector3(0f, -0.14f, 0.05f), new Vector3(0.56f, 0.80f, 0.52f), bellyMat, false, new Vector3(90f, 0f, 0f));

            // Characteristic tiger stripes along body
            for (int i = -2; i <= 2; i++)
            {
                float zOff = i * 0.32f;
                CreatePart(PrimitiveType.Cube, bodyPivot.transform, $"Stripe_{i}", new Vector3(0f, 0.14f, zOff), new Vector3(0.79f, 0.35f, 0.08f), stripeMat);
            }

            // Head & muzzle
            GameObject headPivot = new GameObject("HeadPivot");
            headPivot.transform.SetParent(bodyPivot.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.22f, 0.96f);
            rig.HeadPivot = headPivot.transform;

            CreatePart(PrimitiveType.Sphere, headPivot.transform, "Cranium", Vector3.zero, new Vector3(0.54f, 0.48f, 0.58f), coatMat);
            CreatePart(PrimitiveType.Cube, headPivot.transform, "Muzzle", new Vector3(0f, -0.07f, 0.29f), new Vector3(0.30f, 0.22f, 0.28f), bellyMat);
            CreatePart(PrimitiveType.Sphere, headPivot.transform, "Nose", new Vector3(0f, -0.01f, 0.43f), new Vector3(0.11f, 0.09f, 0.09f), stripeMat);
            CreatePart(PrimitiveType.Sphere, headPivot.transform, "EarL", new Vector3(-0.20f, 0.24f, -0.02f), new Vector3(0.14f, 0.15f, 0.10f), coatMat);
            CreatePart(PrimitiveType.Sphere, headPivot.transform, "EarR", new Vector3(0.20f, 0.24f, -0.02f), new Vector3(0.14f, 0.15f, 0.10f), coatMat);
            CreatePart(PrimitiveType.Sphere, headPivot.transform, "EyeL", new Vector3(-0.14f, 0.07f, 0.24f), new Vector3(0.08f, 0.08f, 0.08f), eyeMat);
            CreatePart(PrimitiveType.Sphere, headPivot.transform, "EyeR", new Vector3(0.14f, 0.07f, 0.24f), new Vector3(0.08f, 0.08f, 0.08f), eyeMat);
            CreatePart(PrimitiveType.Cube, headPivot.transform, "ForeheadStripe", new Vector3(0f, 0.20f, 0.10f), new Vector3(0.22f, 0.06f, 0.18f), stripeMat);

            // Tail
            GameObject tailPivot = new GameObject("TailPivot");
            tailPivot.transform.SetParent(bodyPivot.transform, false);
            tailPivot.transform.localPosition = new Vector3(0f, 0.10f, -0.88f);
            tailPivot.transform.localEulerAngles = new Vector3(-28f, 0f, 0f);
            rig.TailPivot = tailPivot.transform;

            CreatePart(PrimitiveType.Capsule, tailPivot.transform, "TailMain", new Vector3(0f, 0f, -0.45f), new Vector3(0.12f, 0.50f, 0.12f), coatMat, false, new Vector3(90f, 0f, 0f));
            CreatePart(PrimitiveType.Sphere, tailPivot.transform, "TailTip", new Vector3(0f, 0f, -0.92f), new Vector3(0.13f, 0.13f, 0.13f), stripeMat);

            // 4 articulated legs
            rig.FrontLeftLeg = CreateTigerLeg(bodyPivot.transform, "FrontLeftLeg", new Vector3(-0.26f, -0.10f, 0.58f), coatMat, bellyMat, stripeMat);
            rig.FrontRightLeg = CreateTigerLeg(bodyPivot.transform, "FrontRightLeg", new Vector3(0.26f, -0.10f, 0.58f), coatMat, bellyMat, stripeMat);
            rig.BackLeftLeg = CreateTigerLeg(bodyPivot.transform, "BackLeftLeg", new Vector3(-0.26f, -0.10f, -0.58f), coatMat, bellyMat, stripeMat);
            rig.BackRightLeg = CreateTigerLeg(bodyPivot.transform, "BackRightLeg", new Vector3(0.26f, -0.10f, -0.58f), coatMat, bellyMat, stripeMat);

            return root;
        }

        private static Transform CreateTigerLeg(Transform parent, string name, Vector3 pivotPos, Material coat, Material paw, Material stripe)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pivotPos;

            CreatePart(PrimitiveType.Capsule, pivot.transform, "Upper", new Vector3(0f, -0.32f, 0f), new Vector3(0.20f, 0.34f, 0.22f), coat);
            CreatePart(PrimitiveType.Cube, pivot.transform, "Band", new Vector3(0f, -0.28f, 0f), new Vector3(0.21f, 0.08f, 0.23f), stripe);
            CreatePart(PrimitiveType.Sphere, pivot.transform, "Paw", new Vector3(0f, -0.64f, 0.05f), new Vector3(0.21f, 0.14f, 0.26f), paw);

            return pivot.transform;
        }

        /// <summary>
        /// Builds the Forest Rescue Officer in khaki uniform, tactical vest, and ranger hat.
        /// </summary>
        public static GameObject CreateOfficerModel(Transform parent)
        {
            GameObject root = new GameObject("OfficerVisual");
            root.transform.SetParent(parent, false);
            HumanoidVisualRig rig = root.AddComponent<HumanoidVisualRig>();

            Material khakiMat = GetMaterial(new Color(0.72f, 0.61f, 0.40f), 0f, 0.2f);
            Material vestMat = GetMaterial(new Color(0.22f, 0.36f, 0.20f), 0f, 0.25f);
            Material skinMat = GetMaterial(new Color(0.66f, 0.45f, 0.31f), 0f, 0.25f);
            Material bootMat = GetMaterial(new Color(0.18f, 0.12f, 0.08f), 0.1f, 0.3f);
            Material hatMat = GetMaterial(new Color(0.45f, 0.35f, 0.20f), 0f, 0.2f);
            Material badgeMat = GetMaterial(new Color(0.95f, 0.78f, 0.18f), 0.6f, 0.7f);

            // Legs
            rig.LeftLeg = CreateHumanLimb(root.transform, "LeftLeg", new Vector3(-0.14f, 0.85f, 0f), new Vector3(0.19f, 0.42f, 0.19f), khakiMat, bootMat, true);
            rig.RightLeg = CreateHumanLimb(root.transform, "RightLeg", new Vector3(0.14f, 0.85f, 0f), new Vector3(0.19f, 0.42f, 0.19f), khakiMat, bootMat, true);

            // Torso & rescue vest
            GameObject torso = new GameObject("Torso");
            torso.transform.SetParent(root.transform, false);
            torso.transform.localPosition = new Vector3(0f, 1.22f, 0f);
            rig.Torso = torso.transform;

            CreatePart(PrimitiveType.Cube, torso.transform, "KhakiShirt", Vector3.zero, new Vector3(0.50f, 0.66f, 0.28f), khakiMat);
            CreatePart(PrimitiveType.Cube, torso.transform, "RescueVest", new Vector3(0f, 0.02f, 0f), new Vector3(0.53f, 0.54f, 0.31f), vestMat);
            CreatePart(PrimitiveType.Cube, torso.transform, "Badge", new Vector3(0.14f, 0.16f, 0.16f), new Vector3(0.09f, 0.09f, 0.02f), badgeMat);
            CreatePart(PrimitiveType.Cube, torso.transform, "Radio", new Vector3(-0.18f, 0.20f, 0.15f), new Vector3(0.07f, 0.14f, 0.05f), bootMat);

            // Arms
            rig.LeftArm = CreateHumanLimb(torso.transform, "LeftArm", new Vector3(-0.33f, 0.25f, 0f), new Vector3(0.15f, 0.32f, 0.15f), khakiMat, skinMat, false);
            rig.RightArm = CreateHumanLimb(torso.transform, "RightArm", new Vector3(0.33f, 0.25f, 0f), new Vector3(0.15f, 0.32f, 0.15f), khakiMat, skinMat, false);

            // Head & Ranger Hat
            GameObject head = new GameObject("Head");
            head.transform.SetParent(torso.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            rig.Head = head.transform;

            CreatePart(PrimitiveType.Sphere, head.transform, "HeadMesh", Vector3.zero, new Vector3(0.30f, 0.32f, 0.30f), skinMat);
            CreatePart(PrimitiveType.Cylinder, head.transform, "HatBrim", new Vector3(0f, 0.13f, 0f), new Vector3(0.48f, 0.03f, 0.48f), hatMat);
            CreatePart(PrimitiveType.Cylinder, head.transform, "HatCrown", new Vector3(0f, 0.22f, 0f), new Vector3(0.29f, 0.10f, 0.29f), hatMat);

            return root;
        }

        /// <summary>
        /// Builds a civilian character styled by role.
        /// </summary>
        public static GameObject CreateCivilianModel(Transform parent, CivilianRole role)
        {
            GameObject root = new GameObject($"CivilianVisual_{role}");
            root.transform.SetParent(parent, false);
            HumanoidVisualRig rig = root.AddComponent<HumanoidVisualRig>();

            Color shirtColor;
            Color pantsColor;
            float heightScale = 1f;

            switch (role)
            {
                case CivilianRole.Student:
                    shirtColor = new Color(0.92f, 0.94f, 0.98f);
                    pantsColor = new Color(0.15f, 0.22f, 0.45f);
                    heightScale = 0.84f;
                    break;
                case CivilianRole.Teacher:
                    shirtColor = new Color(0.58f, 0.24f, 0.48f);
                    pantsColor = new Color(0.22f, 0.22f, 0.26f);
                    break;
                case CivilianRole.CollegeStudent:
                    shirtColor = new Color(0.18f, 0.62f, 0.78f);
                    pantsColor = new Color(0.16f, 0.24f, 0.36f);
                    break;
                case CivilianRole.Shopkeeper:
                    shirtColor = new Color(0.90f, 0.65f, 0.20f);
                    pantsColor = new Color(0.85f, 0.85f, 0.82f);
                    break;
                case CivilianRole.HospitalStaff:
                    shirtColor = new Color(0.96f, 0.98f, 1f);
                    pantsColor = new Color(0.20f, 0.50f, 0.58f);
                    break;
                case CivilianRole.Resident:
                    shirtColor = new Color(0.32f, 0.62f, 0.40f);
                    pantsColor = new Color(0.25f, 0.24f, 0.22f);
                    break;
                default:
                    shirtColor = new Color(0.80f, 0.36f, 0.32f);
                    pantsColor = new Color(0.22f, 0.24f, 0.28f);
                    break;
            }

            root.transform.localScale = Vector3.one * heightScale;

            Material shirtMat = GetMaterial(shirtColor, 0f, 0.25f);
            Material pantsMat = GetMaterial(pantsColor, 0f, 0.2f);
            Material skinMat = GetMaterial(new Color(0.60f, 0.40f, 0.28f), 0f, 0.25f);
            Material hairMat = GetMaterial(new Color(0.10f, 0.09f, 0.08f), 0f, 0.2f);

            rig.LeftLeg = CreateHumanLimb(root.transform, "LeftLeg", new Vector3(-0.12f, 0.80f, 0f), new Vector3(0.17f, 0.40f, 0.17f), pantsMat, hairMat, true);
            rig.RightLeg = CreateHumanLimb(root.transform, "RightLeg", new Vector3(0.12f, 0.80f, 0f), new Vector3(0.17f, 0.40f, 0.17f), pantsMat, hairMat, true);

            GameObject torso = new GameObject("Torso");
            torso.transform.SetParent(root.transform, false);
            torso.transform.localPosition = new Vector3(0f, 1.16f, 0f);
            rig.Torso = torso.transform;

            CreatePart(PrimitiveType.Cube, torso.transform, "Body", Vector3.zero, new Vector3(0.44f, 0.60f, 0.24f), shirtMat);

            if (role == CivilianRole.Student || role == CivilianRole.CollegeStudent)
            {
                Material bagMat = GetMaterial(new Color(0.18f, 0.18f, 0.22f));
                CreatePart(PrimitiveType.Cube, torso.transform, "Backpack", new Vector3(0f, 0.02f, -0.18f), new Vector3(0.30f, 0.36f, 0.14f), bagMat);
            }
            else if (role == CivilianRole.HospitalStaff)
            {
                Material redMat = GetMaterial(new Color(0.88f, 0.12f, 0.12f));
                CreatePart(PrimitiveType.Cube, torso.transform, "CrossH", new Vector3(0.12f, 0.12f, 0.13f), new Vector3(0.10f, 0.03f, 0.01f), redMat);
                CreatePart(PrimitiveType.Cube, torso.transform, "CrossV", new Vector3(0.12f, 0.12f, 0.13f), new Vector3(0.03f, 0.10f, 0.01f), redMat);
            }

            rig.LeftArm = CreateHumanLimb(torso.transform, "LeftArm", new Vector3(-0.29f, 0.22f, 0f), new Vector3(0.13f, 0.28f, 0.13f), shirtMat, skinMat, false);
            rig.RightArm = CreateHumanLimb(torso.transform, "RightArm", new Vector3(0.29f, 0.22f, 0f), new Vector3(0.13f, 0.28f, 0.13f), shirtMat, skinMat, false);

            GameObject head = new GameObject("Head");
            head.transform.SetParent(torso.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.44f, 0f);
            rig.Head = head.transform;

            CreatePart(PrimitiveType.Sphere, head.transform, "Face", Vector3.zero, new Vector3(0.28f, 0.30f, 0.28f), skinMat);
            CreatePart(PrimitiveType.Sphere, head.transform, "Hair", new Vector3(0f, 0.06f, -0.02f), new Vector3(0.29f, 0.22f, 0.29f), hairMat);

            return root;
        }

        private static Transform CreateHumanLimb(Transform parent, string name, Vector3 pivotPos, Vector3 scale, Material mainMat, Material tipMat, bool isLeg)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pivotPos;

            float yOffset = -scale.y;
            CreatePart(PrimitiveType.Capsule, pivot.transform, "Segment", new Vector3(0f, yOffset, 0f), scale, mainMat);
            Vector3 tipPos = isLeg ? new Vector3(0f, -scale.y * 1.95f, 0.04f) : new Vector3(0f, -scale.y * 1.9f, 0f);
            Vector3 tipScale = isLeg ? new Vector3(scale.x * 1.05f, 0.10f, scale.z * 1.45f) : new Vector3(scale.x * 0.9f, 0.11f, scale.z * 0.9f);
            CreatePart(PrimitiveType.Sphere, pivot.transform, "End", tipPos, tipScale, tipMat);

            return pivot.transform;
        }

        /// <summary>
        /// Builds the wildlife surveillance quadcopter drone with spinning rotors and scanning cone.
        /// </summary>
        public static GameObject CreateDroneModel(Transform parent)
        {
            GameObject root = new GameObject("DroneVisual");
            root.transform.SetParent(parent, false);
            DroneVisualRig rig = root.AddComponent<DroneVisualRig>();

            Material hullMat = GetMaterial(new Color(0.16f, 0.19f, 0.24f), 0.5f, 0.65f);
            Material accentMat = GetMaterial(new Color(0.12f, 0.62f, 0.95f), 0.2f, 0.6f, new Color(0.05f, 0.25f, 0.45f));
            Material rotorMat = GetMaterial(new Color(0.10f, 0.10f, 0.12f), 0.3f, 0.5f, null, true);
            rotorMat.color = new Color(0.25f, 0.25f, 0.30f, 0.55f);
            Material coneMat = GetMaterial(new Color(0.15f, 0.85f, 1.0f, 0.16f), 0f, 0.1f, new Color(0.08f, 0.40f, 0.55f), true);

            CreatePart(PrimitiveType.Cube, root.transform, "Chassis", Vector3.zero, new Vector3(0.95f, 0.24f, 1.15f), hullMat);
            CreatePart(PrimitiveType.Sphere, root.transform, "CameraDome", new Vector3(0f, -0.18f, 0.35f), new Vector3(0.32f, 0.26f, 0.32f), accentMat);

            GameObject led = CreatePart(PrimitiveType.Sphere, root.transform, "StatusLED", new Vector3(0f, 0.16f, 0f), new Vector3(0.22f, 0.12f, 0.22f), accentMat);
            rig.StatusLedRenderer = led.GetComponent<Renderer>();

            Vector3[] armOffsets =
            {
                new Vector3(-0.78f, 0.05f, 0.78f),
                new Vector3(0.78f, 0.05f, 0.78f),
                new Vector3(-0.78f, 0.05f, -0.78f),
                new Vector3(0.78f, 0.05f, -0.78f)
            };

            rig.Rotors = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 armDir = armOffsets[i];
                Vector3 mid = armDir * 0.5f;
                GameObject arm = CreatePart(PrimitiveType.Cube, root.transform, $"Arm_{i}", mid, new Vector3(0.12f, 0.08f, 1.15f), hullMat);
                arm.transform.LookAt(root.transform.TransformPoint(armDir));

                GameObject motor = CreatePart(PrimitiveType.Cylinder, root.transform, $"Motor_{i}", armDir, new Vector3(0.18f, 0.10f, 0.18f), hullMat);
                GameObject rotor = new GameObject($"Rotor_{i}");
                rotor.transform.SetParent(motor.transform, false);
                rotor.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                CreatePart(PrimitiveType.Cube, rotor.transform, "BladeA", Vector3.zero, new Vector3(0.95f, 0.02f, 0.12f), rotorMat);
                CreatePart(PrimitiveType.Cube, rotor.transform, "BladeB", Vector3.zero, new Vector3(0.12f, 0.02f, 0.95f), rotorMat);
                rig.Rotors[i] = rotor.transform;
            }

            // Downward scanning cone
            GameObject cone = CreatePart(PrimitiveType.Cylinder, root.transform, "ScanCone", new Vector3(0f, -6.5f, 0f), new Vector3(5.2f, 6.2f, 5.2f), coneMat);
            rig.ScanCone = cone;

            GameObject lightGo = new GameObject("ScanSpotlight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            lightGo.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            Light spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.25f, 0.88f, 1f);
            spot.intensity = 4.5f;
            spot.range = 45f;
            spot.spotAngle = 42f;
            rig.ScanSpotlight = spot;

            return root;
        }

        /// <summary>
        /// Builds a tree with trunk collider and LODGroup optimization.
        /// </summary>
        public static GameObject CreateTree(Transform parent, Vector3 worldPos, float scale = 1f, bool isPalm = false)
        {
            GameObject tree = new GameObject(isPalm ? "PalmTree" : "ForestTree");
            tree.transform.SetParent(parent, false);
            tree.transform.position = worldPos;
            tree.transform.localScale = Vector3.one * scale;

            Material trunkMat = GetMaterial(new Color(0.36f, 0.24f, 0.14f), 0f, 0.15f);
            Material leafMat = GetMaterial(isPalm ? new Color(0.18f, 0.52f, 0.18f) : new Color(0.12f, 0.42f, 0.16f), 0f, 0.15f);
            Material leafDarkMat = GetMaterial(new Color(0.09f, 0.32f, 0.12f), 0f, 0.15f);

            List<Renderer> lod0Renderers = new List<Renderer>();
            List<Renderer> lod1Renderers = new List<Renderer>();

            if (isPalm)
            {
                GameObject trunk = CreatePart(PrimitiveType.Cylinder, tree.transform, "Trunk", new Vector3(0f, 3.2f, 0f), new Vector3(0.45f, 3.2f, 0.45f), trunkMat, true);
                lod0Renderers.Add(trunk.GetComponent<Renderer>());
                lod1Renderers.Add(trunk.GetComponent<Renderer>());

                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 60f;
                    GameObject frond = CreatePart(PrimitiveType.Cube, tree.transform, $"Frond_{i}", new Vector3(0f, 6.2f, 0f), new Vector3(0.7f, 0.12f, 3.4f), leafMat);
                    frond.transform.localEulerAngles = new Vector3(18f, angle, 0f);
                    frond.transform.localPosition += frond.transform.forward * 1.4f;
                    lod0Renderers.Add(frond.GetComponent<Renderer>());
                    if (i % 2 == 0) lod1Renderers.Add(frond.GetComponent<Renderer>());
                }
            }
            else
            {
                GameObject trunk = CreatePart(PrimitiveType.Cylinder, tree.transform, "Trunk", new Vector3(0f, 2.1f, 0f), new Vector3(0.65f, 2.1f, 0.65f), trunkMat, true);
                lod0Renderers.Add(trunk.GetComponent<Renderer>());
                lod1Renderers.Add(trunk.GetComponent<Renderer>());

                GameObject c1 = CreatePart(PrimitiveType.Sphere, tree.transform, "CanopyMain", new Vector3(0f, 4.9f, 0f), new Vector3(3.8f, 3.2f, 3.8f), leafMat);
                GameObject c2 = CreatePart(PrimitiveType.Sphere, tree.transform, "CanopyTop", new Vector3(0.4f, 6.3f, -0.3f), new Vector3(2.6f, 2.3f, 2.6f), leafDarkMat);
                lod0Renderers.Add(c1.GetComponent<Renderer>());
                lod0Renderers.Add(c2.GetComponent<Renderer>());
                lod1Renderers.Add(c1.GetComponent<Renderer>());
            }

            LODGroup lod = tree.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(0.35f, lod0Renderers.ToArray()),
                new LOD(0.05f, lod1Renderers.ToArray())
            });
            lod.RecalculateBounds();

            return tree;
        }

        public static GameObject CreateStreetLight(Transform parent, Vector3 pos, float yaw)
        {
            GameObject pole = new GameObject("StreetLight");
            pole.transform.SetParent(parent, false);
            pole.transform.position = pos;
            pole.transform.localEulerAngles = new Vector3(0f, yaw, 0f);

            Material metalMat = GetMaterial(new Color(0.24f, 0.27f, 0.30f), 0.6f, 0.5f);
            Material bulbMat = GetMaterial(new Color(1f, 0.92f, 0.70f), 0f, 0.8f, new Color(1f, 0.85f, 0.55f));

            CreatePart(PrimitiveType.Cylinder, pole.transform, "Post", new Vector3(0f, 2.8f, 0f), new Vector3(0.18f, 2.8f, 0.18f), metalMat, true);
            CreatePart(PrimitiveType.Cube, pole.transform, "Arm", new Vector3(0f, 5.45f, 0.75f), new Vector3(0.12f, 0.12f, 1.5f), metalMat);
            CreatePart(PrimitiveType.Cube, pole.transform, "Lamp", new Vector3(0f, 5.36f, 1.45f), new Vector3(0.45f, 0.12f, 0.30f), bulbMat);

            return pole;
        }

        public static GameObject CreateVehicle(Transform parent, Vector3 pos, float yaw, Color bodyColor, bool isBus = false, bool isAmbulance = false)
        {
            GameObject car = new GameObject(isBus ? "CityBus" : (isAmbulance ? "Ambulance" : "CityVehicle"));
            car.transform.SetParent(parent, false);
            car.transform.position = pos;
            car.transform.localEulerAngles = new Vector3(0f, yaw, 0f);

            Material bodyMat = GetMaterial(bodyColor, 0.25f, 0.65f);
            Material glassMat = GetMaterial(new Color(0.18f, 0.28f, 0.38f), 0.3f, 0.9f);
            Material tireMat = GetMaterial(new Color(0.10f, 0.10f, 0.10f), 0f, 0.2f);

            if (isBus)
            {
                CreatePart(PrimitiveType.Cube, car.transform, "BusHull", new Vector3(0f, 1.55f, 0f), new Vector3(2.4f, 2.3f, 8.2f), bodyMat, true);
                CreatePart(PrimitiveType.Cube, car.transform, "BusWindows", new Vector3(0f, 1.95f, 0.05f), new Vector3(2.44f, 0.85f, 7.2f), glassMat);
                AddWheels(car.transform, 1.15f, 2.6f, tireMat);
            }
            else if (isAmbulance)
            {
                Material redMat = GetMaterial(new Color(0.90f, 0.12f, 0.12f), 0f, 0.6f, new Color(0.4f, 0f, 0f));
                CreatePart(PrimitiveType.Cube, car.transform, "VanBody", new Vector3(0f, 1.25f, -0.35f), new Vector3(2.1f, 1.85f, 4.3f), bodyMat, true);
                CreatePart(PrimitiveType.Cube, car.transform, "Cab", new Vector3(0f, 1.05f, 2.0f), new Vector3(2.0f, 1.45f, 1.5f), bodyMat, true);
                CreatePart(PrimitiveType.Cube, car.transform, "Stripe", new Vector3(0f, 1.15f, -0.35f), new Vector3(2.14f, 0.25f, 4.32f), redMat);
                CreatePart(PrimitiveType.Cube, car.transform, "LightBar", new Vector3(0f, 2.25f, 1.5f), new Vector3(1.1f, 0.20f, 0.35f), redMat);
                AddWheels(car.transform, 1.0f, 1.65f, tireMat);
            }
            else
            {
                CreatePart(PrimitiveType.Cube, car.transform, "Chassis", new Vector3(0f, 0.65f, 0f), new Vector3(1.9f, 0.72f, 4.1f), bodyMat, true);
                CreatePart(PrimitiveType.Cube, car.transform, "Cabin", new Vector3(0f, 1.22f, -0.15f), new Vector3(1.65f, 0.65f, 2.15f), glassMat);
                AddWheels(car.transform, 0.92f, 1.35f, tireMat);
            }

            NavMeshObstacle obs = car.AddComponent<NavMeshObstacle>();
            obs.carving = true;
            obs.size = isBus ? new Vector3(2.6f, 2.6f, 8.4f) : new Vector3(2.2f, 2.0f, 4.4f);
            obs.center = new Vector3(0f, 1.1f, 0f);

            return car;
        }

        private static void AddWheels(Transform parent, float halfWidth, float halfLen, Material tireMat)
        {
            Vector3[] positions =
            {
                new Vector3(-halfWidth, 0.35f, halfLen),
                new Vector3(halfWidth, 0.35f, halfLen),
                new Vector3(-halfWidth, 0.35f, -halfLen),
                new Vector3(halfWidth, 0.35f, -halfLen)
            };
            for (int i = 0; i < 4; i++)
            {
                CreatePart(PrimitiveType.Cylinder, parent, $"Wheel_{i}", positions[i], new Vector3(0.70f, 0.20f, 0.70f), tireMat, false, new Vector3(0f, 0f, 90f));
            }
        }

        /// <summary>
        /// Creates a clearly legible 3D world signboard with a TextMeshPro label.
        /// </summary>
        public static GameObject CreateLocationSignboard(Transform parent, Vector3 worldPos, string locationName, Color accentColor)
        {
            GameObject signRoot = new GameObject($"Sign_{locationName}");
            signRoot.transform.SetParent(parent, false);
            signRoot.transform.position = worldPos;

            Material postMat = GetMaterial(new Color(0.22f, 0.24f, 0.28f), 0.5f, 0.5f);
            Material boardMat = GetMaterial(new Color(0.10f, 0.14f, 0.18f), 0.1f, 0.3f);
            Material trimMat = GetMaterial(accentColor, 0.2f, 0.5f, accentColor * 0.25f);

            CreatePart(PrimitiveType.Cylinder, signRoot.transform, "PostL", new Vector3(-2.4f, 2.5f, 0f), new Vector3(0.18f, 2.5f, 0.18f), postMat);
            CreatePart(PrimitiveType.Cylinder, signRoot.transform, "PostR", new Vector3(2.4f, 2.5f, 0f), new Vector3(0.18f, 2.5f, 0.18f), postMat);
            CreatePart(PrimitiveType.Cube, signRoot.transform, "Board", new Vector3(0f, 4.4f, 0f), new Vector3(5.6f, 1.45f, 0.22f), boardMat);
            CreatePart(PrimitiveType.Cube, signRoot.transform, "TopStrip", new Vector3(0f, 5.18f, 0f), new Vector3(5.7f, 0.16f, 0.26f), trimMat);

            // Front & back TMP 3D labels so readable from either approach
            CreateWorldText(signRoot.transform, "LabelFront", new Vector3(0f, 4.4f, -0.14f), Quaternion.identity, locationName);
            CreateWorldText(signRoot.transform, "LabelBack", new Vector3(0f, 4.4f, 0.14f), Quaternion.Euler(0f, 180f, 0f), locationName);

            return signRoot;
        }

        private static void CreateWorldText(Transform parent, string name, Vector3 localPos, Quaternion rot, string text)
        {
            GameObject textGo = new GameObject(name);
            textGo.transform.SetParent(parent, false);
            textGo.transform.localPosition = localPos;
            textGo.transform.localRotation = rot;

            TextMeshPro tmp = textGo.AddComponent<TextMeshPro>();
            UIFactory.EnsureFont(tmp);
            tmp.text = text.ToUpperInvariant();
            tmp.fontSize = 4.6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            RectTransform rt = tmp.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(5.2f, 1.2f);
        }
    }
}
