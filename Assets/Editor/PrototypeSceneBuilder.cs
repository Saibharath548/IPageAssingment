using System;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DroneCombat.Editor
{
    /// <summary>
    /// Automates creation of tags, procedural WAV audio clips, URP materials, prefabs, NavMesh, and SampleScene.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Tools/Build Drone Combat Prototype")]
        public static void BuildAll()
        {
            EnsureFolder("Assets/Audio");
            EnsureFolder("Assets/Materials");
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Scenes");

            EnsureTags("Target", "Enemy", "Player");
            GenerateAudioAssets();
            AssetDatabase.Refresh();

            AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/DroneHover.wav");
            AudioClip launchClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/MissileLaunch.wav");
            AudioClip explosionClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Explosion.wav");
            AudioClip shootClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/EnemyShoot.wav");

            Material groundMat = CreateLitMaterial("GroundMat", new Color(0.22f, 0.25f, 0.23f));
            Material coverMat = CreateLitMaterial("CoverMat", new Color(0.42f, 0.44f, 0.47f));
            Material droneBodyMat = CreateLitMaterial("DroneBodyMat", new Color(0.15f, 0.17f, 0.2f), 0.4f, 0.6f);
            Material droneAccentMat = CreateLitMaterial("DroneAccentMat", new Color(0.1f, 0.75f, 0.95f), 0.2f, 0.7f);
            Material rotorMat = CreateLitMaterial("RotorMat", new Color(0.08f, 0.08f, 0.09f));
            Material missileMat = CreateLitMaterial("MissileMat", new Color(0.9f, 0.28f, 0.12f), 0.3f, 0.5f);
            Material enemyBodyMat = CreateLitMaterial("EnemyBodyMat", new Color(0.22f, 0.36f, 0.2f));
            Material enemyHelmetMat = CreateLitMaterial("EnemyHelmetMat", new Color(0.14f, 0.2f, 0.14f));
            Material enemySkinMat = CreateLitMaterial("EnemySkinMat", new Color(0.78f, 0.62f, 0.5f));
            Material gunMat = CreateLitMaterial("GunMat", new Color(0.12f, 0.12f, 0.14f), 0.6f, 0.5f);
            Material bulletMat = CreateLitMaterial("BulletMat", new Color(1f, 0.85f, 0.2f), 0f, 0.2f, new Color(1f, 0.55f, 0.1f) * 2f);
            Material targetRedMat = CreateLitMaterial("TargetRedMat", new Color(0.85f, 0.18f, 0.18f));
            Material targetWhiteMat = CreateLitMaterial("TargetWhiteMat", new Color(0.92f, 0.92f, 0.92f));
            Material particleMat = CreateParticleMaterial("ParticleMat");

            GameObject explosionVfxPrefab = CreateExplosionVfxPrefab(particleMat);
            GameObject bulletHitVfxPrefab = CreateBulletHitVfxPrefab(particleMat);
            Missile missilePrefab = CreateMissilePrefab(missileMat, particleMat, explosionVfxPrefab, explosionClip);
            EnemyBullet bulletPrefab = CreateEnemyBulletPrefab(bulletMat, bulletHitVfxPrefab);
            GameObject enemyPrefab = CreateEnemyPrefab(enemyBodyMat, enemyHelmetMat, enemySkinMat, gunMat, particleMat, bulletPrefab, shootClip, explosionVfxPrefab, explosionClip);
            GameObject targetPrefab = CreateTargetPrefab(targetRedMat, targetWhiteMat, coverMat, explosionVfxPrefab, explosionClip);
            GameObject dronePrefab = CreateDronePrefab(droneBodyMat, droneAccentMat, rotorMat, particleMat, missilePrefab, hoverClip, launchClip, explosionVfxPrefab, explosionClip);

            BuildScene(groundMat, coverMat, dronePrefab, enemyPrefab, targetPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PrototypeSceneBuilder] Drone Combat Prototype built successfully.");
        }

        [MenuItem("Tools/Capture Prototype Screenshots")]
        public static void CaptureScreenshots()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[PrototypeSceneBuilder] Could not open SampleScene.");
                return;
            }

            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
            Directory.CreateDirectory(outDir);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                RenderCameraToPng(mainCam, Path.Combine(outDir, "01_Drone_Gameplay_View.png"), 1920, 1080);
            }

            GameObject tempCamGo = new GameObject("ScreenshotTempCam");
            Camera tempCam = tempCamGo.AddComponent<Camera>();
            tempCam.clearFlags = CameraClearFlags.Skybox;
            tempCam.fieldOfView = 60f;

            tempCam.transform.position = new Vector3(-18f, 4.2f, -15f);
            tempCam.transform.LookAt(new Vector3(-24f, 1.5f, -4f));
            RenderCameraToPng(tempCam, Path.Combine(outDir, "02_Enemy_And_Target_View.png"), 1920, 1080);

            tempCam.transform.position = new Vector3(0f, 38f, -48f);
            tempCam.transform.LookAt(new Vector3(0f, 0f, 8f));
            RenderCameraToPng(tempCam, Path.Combine(outDir, "03_Arena_Overview.png"), 1920, 1080);

            UnityEngine.Object.DestroyImmediate(tempCamGo);
            Debug.Log("[PrototypeSceneBuilder] Screenshots captured to Screenshots/");
        }

        private static void RenderCameraToPng(Camera cam, string filePath, int width, int height)
        {
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;

            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);

            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(filePath, png);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string folderName = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static void EnsureTags(params string[] requiredTags)
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");

            foreach (string tag in requiredTags)
            {
                if (tag == "Player" || tag == "Untagged")
                    continue;

                bool found = false;
                for (int i = 0; i < tagsProp.arraySize; i++)
                {
                    if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    int index = tagsProp.arraySize;
                    tagsProp.InsertArrayElementAtIndex(index);
                    tagsProp.GetArrayElementAtIndex(index).stringValue = tag;
                }
            }

            tagManager.ApplyModifiedProperties();
        }

        private static Material CreateLitMaterial(string name, Color color, float metallic = 0f, float smoothness = 0.3f, Color? emission = null)
        {
            string path = $"Assets/Materials/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static Material CreateParticleMaterial(string name)
        {
            string path = $"Assets/Materials/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static GameObject CreateExplosionVfxPrefab(Material particleMat)
        {
            GameObject go = new GameObject("ExplosionVFX");
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.5f, 0.1f), new Color(1f, 0.9f, 0.2f));
            main.gravityModifier = 0.3f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMat;

            go.AddComponent<AutoDestroyVfx>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/ExplosionVFX.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateBulletHitVfxPrefab(Material particleMat)
        {
            GameObject go = new GameObject("BulletHitVFX");
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = 0.25f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startColor = new Color(1f, 0.85f, 0.25f);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;
            go.AddComponent<AutoDestroyVfx>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/BulletHitVFX.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static Missile CreateMissilePrefab(Material missileMat, Material particleMat, GameObject explosionVfxPrefab, AudioClip explosionClip)
        {
            GameObject go = new GameObject("Missile");
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            col.direction = 2; // Z-axis
            col.radius = 0.18f;
            col.height = 1.1f;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.22f, 0.45f, 0.22f);
            body.GetComponent<Renderer>().sharedMaterial = missileMat;

            GameObject trailGo = new GameObject("TrailVFX");
            trailGo.transform.SetParent(go.transform, false);
            trailGo.transform.localPosition = new Vector3(0f, 0f, -0.5f);
            ParticleSystem ps = trailGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.3f;
            main.startSpeed = 1f;
            main.startSize = 0.25f;
            main.startColor = new Color(1f, 0.7f, 0.25f);
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            trailGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;

            Missile missile = go.AddComponent<Missile>();
            SerializedObject so = new SerializedObject(missile);
            so.FindProperty("explosionVfxPrefab").objectReferenceValue = explosionVfxPrefab;
            so.FindProperty("explosionClip").objectReferenceValue = explosionClip;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/Missile.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<Missile>();
        }

        private static EnemyBullet CreateEnemyBulletPrefab(Material bulletMat, GameObject hitVfxPrefab)
        {
            GameObject go = new GameObject("EnemyBullet");
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            SphereCollider col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.22f;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = Vector3.one * 0.28f;
            visual.GetComponent<Renderer>().sharedMaterial = bulletMat;

            EnemyBullet bullet = go.AddComponent<EnemyBullet>();
            SerializedObject so = new SerializedObject(bullet);
            so.FindProperty("hitVfxPrefab").objectReferenceValue = hitVfxPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/EnemyBullet.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<EnemyBullet>();
        }

        private static GameObject CreateEnemyPrefab(
            Material bodyMat,
            Material helmetMat,
            Material skinMat,
            Material gunMat,
            Material particleMat,
            EnemyBullet bulletPrefab,
            AudioClip shootClip,
            GameObject explosionVfxPrefab,
            AudioClip explosionClip)
        {
            GameObject go = new GameObject("EnemySoldier");
            go.tag = "Enemy";

            NavMeshAgent agent = go.AddComponent<NavMeshAgent>();
            agent.speed = 3.8f;
            agent.angularSpeed = 240f;
            agent.acceleration = 10f;
            agent.stoppingDistance = 0.5f;
            agent.radius = 0.45f;
            agent.height = 2.0f;

            CapsuleCollider bodyCol = go.AddComponent<CapsuleCollider>();
            bodyCol.center = new Vector3(0f, 1.0f, 0f);
            bodyCol.radius = 0.45f;
            bodyCol.height = 2.0f;

            SphereCollider detectionZone = go.AddComponent<SphereCollider>();
            detectionZone.isTrigger = true;
            detectionZone.radius = 26f;

            Health health = go.AddComponent<Health>();
            SerializedObject healthSo = new SerializedObject(health);
            healthSo.FindProperty("maxHealth").floatValue = 100f;
            healthSo.FindProperty("deathVfxPrefab").objectReferenceValue = explosionVfxPrefab;
            healthSo.FindProperty("deathClip").objectReferenceValue = explosionClip;
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            AudioSource audioSource = go.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0.7f;

            // Stylized Soldier Visuals
            CreatePrimitiveChild("LegLeft", PrimitiveType.Capsule, go.transform, new Vector3(-0.18f, 0.45f, 0f), new Vector3(0.24f, 0.45f, 0.24f), bodyMat);
            CreatePrimitiveChild("LegRight", PrimitiveType.Capsule, go.transform, new Vector3(0.18f, 0.45f, 0f), new Vector3(0.24f, 0.45f, 0.24f), bodyMat);
            CreatePrimitiveChild("Torso", PrimitiveType.Cube, go.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.65f, 0.75f, 0.35f), bodyMat);
            CreatePrimitiveChild("Head", PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.72f, 0f), new Vector3(0.36f, 0.38f, 0.36f), skinMat);
            CreatePrimitiveChild("Helmet", PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.82f, 0f), new Vector3(0.42f, 0.28f, 0.42f), helmetMat);

            GameObject eyePoint = new GameObject("EyePoint");
            eyePoint.transform.SetParent(go.transform, false);
            eyePoint.transform.localPosition = new Vector3(0f, 1.7f, 0.2f);

            GameObject weaponPivot = new GameObject("WeaponPivot");
            weaponPivot.transform.SetParent(go.transform, false);
            weaponPivot.transform.localPosition = new Vector3(0.32f, 1.3f, 0.2f);

            CreatePrimitiveChild("RifleBody", PrimitiveType.Cube, weaponPivot.transform, new Vector3(0f, 0f, 0.35f), new Vector3(0.12f, 0.14f, 0.85f), gunMat);

            GameObject muzzlePoint = new GameObject("MuzzlePoint");
            muzzlePoint.transform.SetParent(weaponPivot.transform, false);
            muzzlePoint.transform.localPosition = new Vector3(0f, 0.02f, 0.85f);

            ParticleSystem muzzleFlash = muzzlePoint.AddComponent<ParticleSystem>();
            var mfMain = muzzleFlash.main;
            mfMain.duration = 0.1f;
            mfMain.loop = false;
            mfMain.playOnAwake = false;
            mfMain.startLifetime = 0.1f;
            mfMain.startSpeed = 4f;
            mfMain.startSize = 0.35f;
            mfMain.startColor = new Color(1f, 0.8f, 0.2f);
            var mfEmit = muzzleFlash.emission;
            mfEmit.rateOverTime = 0f;
            mfEmit.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
            muzzlePoint.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;

            EnemyAI ai = go.AddComponent<EnemyAI>();
            SerializedObject aiSo = new SerializedObject(ai);
            aiSo.FindProperty("eyePoint").objectReferenceValue = eyePoint.transform;
            aiSo.FindProperty("weaponPivot").objectReferenceValue = weaponPivot.transform;
            aiSo.FindProperty("muzzlePoint").objectReferenceValue = muzzlePoint.transform;
            aiSo.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
            aiSo.FindProperty("muzzleFlash").objectReferenceValue = muzzleFlash;
            aiSo.FindProperty("audioSource").objectReferenceValue = audioSource;
            aiSo.FindProperty("shootClip").objectReferenceValue = shootClip;
            aiSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/EnemySoldier.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateTargetPrefab(Material redMat, Material whiteMat, Material standMat, GameObject explosionVfxPrefab, AudioClip explosionClip)
        {
            GameObject go = new GameObject("DummyTarget");
            go.tag = "Target";

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.3f, 0f);
            col.size = new Vector3(2.0f, 2.6f, 0.6f);

            Health health = go.AddComponent<Health>();
            SerializedObject healthSo = new SerializedObject(health);
            healthSo.FindProperty("maxHealth").floatValue = 50f;
            healthSo.FindProperty("deathVfxPrefab").objectReferenceValue = explosionVfxPrefab;
            healthSo.FindProperty("deathClip").objectReferenceValue = explosionClip;
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            go.AddComponent<DestructibleTarget>();

            CreatePrimitiveChild("Base", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.3f, 0.8f), standMat);
            CreatePrimitiveChild("Post", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.25f, 1.2f, 0.25f), standMat);
            CreatePrimitiveChild("OuterRing", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.85f, 0f), new Vector3(1.9f, 0.1f, 1.9f), redMat, Quaternion.Euler(90f, 0f, 0f));
            CreatePrimitiveChild("MiddleRing", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.85f, 0f), new Vector3(1.25f, 0.12f, 1.25f), whiteMat, Quaternion.Euler(90f, 0f, 0f));
            CreatePrimitiveChild("Bullseye", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.85f, 0f), new Vector3(0.55f, 0.14f, 0.55f), redMat, Quaternion.Euler(90f, 0f, 0f));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/DummyTarget.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateDronePrefab(
            Material bodyMat,
            Material accentMat,
            Material rotorMat,
            Material particleMat,
            Missile missilePrefab,
            AudioClip hoverClip,
            AudioClip launchClip,
            GameObject explosionVfxPrefab,
            AudioClip explosionClip)
        {
            GameObject go = new GameObject("PlayerDrone");
            go.tag = "Player";

            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.freezeRotation = true;

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(2.2f, 0.7f, 2.2f);

            Health health = go.AddComponent<Health>();
            SerializedObject healthSo = new SerializedObject(health);
            healthSo.FindProperty("maxHealth").floatValue = 100f;
            healthSo.FindProperty("destroyOnDeath").boolValue = false;
            healthSo.FindProperty("deathVfxPrefab").objectReferenceValue = explosionVfxPrefab;
            healthSo.FindProperty("deathClip").objectReferenceValue = explosionClip;
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            AudioSource hoverSource = go.AddComponent<AudioSource>();
            hoverSource.clip = hoverClip;
            hoverSource.loop = true;
            hoverSource.volume = 0.25f;
            hoverSource.playOnAwake = true;

            AudioSource weaponSource = go.AddComponent<AudioSource>();
            weaponSource.playOnAwake = false;
            weaponSource.volume = 0.7f;

            GameObject visualModel = new GameObject("VisualModel");
            visualModel.transform.SetParent(go.transform, false);

            CreatePrimitiveChild("Chassis", PrimitiveType.Cube, visualModel.transform, Vector3.zero, new Vector3(1.1f, 0.28f, 1.4f), bodyMat);
            CreatePrimitiveChild("Canopy", PrimitiveType.Sphere, visualModel.transform, new Vector3(0f, 0.16f, 0.2f), new Vector3(0.6f, 0.25f, 0.7f), accentMat);
            CreatePrimitiveChild("MissilePod", PrimitiveType.Cube, visualModel.transform, new Vector3(0f, -0.22f, 0.25f), new Vector3(0.35f, 0.18f, 0.6f), bodyMat);

            Vector3[] armPositions =
            {
                new Vector3(-0.85f, 0.05f, 0.85f),
                new Vector3(0.85f, 0.05f, 0.85f),
                new Vector3(-0.85f, 0.05f, -0.85f),
                new Vector3(0.85f, 0.05f, -0.85f)
            };

            Transform[] rotors = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 armDir = armPositions[i].normalized;
                Quaternion armRot = Quaternion.LookRotation(new Vector3(armDir.x, 0f, armDir.z));
                CreatePrimitiveChild($"Arm_{i}", PrimitiveType.Cube, visualModel.transform, armPositions[i] * 0.5f, new Vector3(0.1f, 0.08f, 1.35f), bodyMat, armRot);

                GameObject rotorDisc = CreatePrimitiveChild($"Rotor_{i}", PrimitiveType.Cube, visualModel.transform, armPositions[i] + Vector3.up * 0.1f, new Vector3(0.95f, 0.03f, 0.12f), rotorMat);
                rotors[i] = rotorDisc.transform;
            }

            GameObject thrusterGo = new GameObject("ThrusterParticles");
            thrusterGo.transform.SetParent(visualModel.transform, false);
            thrusterGo.transform.localPosition = new Vector3(0f, -0.15f, -0.6f);
            thrusterGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ParticleSystem thrusterPs = thrusterGo.AddComponent<ParticleSystem>();
            var tMain = thrusterPs.main;
            tMain.startLifetime = 0.25f;
            tMain.startSpeed = 4f;
            tMain.startSize = 0.2f;
            tMain.startColor = new Color(0.35f, 0.85f, 1f, 0.7f);
            var tEmit = thrusterPs.emission;
            tEmit.rateOverTime = 25f;
            thrusterGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;

            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(go.transform, false);
            firePoint.transform.localPosition = new Vector3(0f, -0.25f, 1.15f);
            firePoint.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);

            ParticleSystem launchPs = firePoint.AddComponent<ParticleSystem>();
            var lMain = launchPs.main;
            lMain.duration = 0.15f;
            lMain.loop = false;
            lMain.playOnAwake = false;
            lMain.startLifetime = 0.2f;
            lMain.startSpeed = 6f;
            lMain.startSize = 0.35f;
            lMain.startColor = new Color(1f, 0.75f, 0.25f);
            var lEmit = launchPs.emission;
            lEmit.rateOverTime = 0f;
            lEmit.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });
            firePoint.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;

            DroneController controller = go.AddComponent<DroneController>();
            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("visualModel").objectReferenceValue = visualModel.transform;
            SerializedProperty rotorsProp = ctrlSo.FindProperty("rotors");
            rotorsProp.arraySize = rotors.Length;
            for (int i = 0; i < rotors.Length; i++)
            {
                rotorsProp.GetArrayElementAtIndex(i).objectReferenceValue = rotors[i];
            }
            ctrlSo.FindProperty("hoverAudioSource").objectReferenceValue = hoverSource;
            ctrlSo.FindProperty("thrusterParticles").objectReferenceValue = thrusterPs;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            DroneWeapon weapon = go.AddComponent<DroneWeapon>();
            SerializedObject wepSo = new SerializedObject(weapon);
            wepSo.FindProperty("missilePrefab").objectReferenceValue = missilePrefab;
            wepSo.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
            wepSo.FindProperty("weaponAudioSource").objectReferenceValue = weaponSource;
            wepSo.FindProperty("fireClip").objectReferenceValue = launchClip;
            wepSo.FindProperty("launchParticles").objectReferenceValue = launchPs;
            wepSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/PlayerDrone.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static void BuildScene(Material groundMat, Material coverMat, GameObject dronePrefab, GameObject enemyPrefab, GameObject targetPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Environment & NavMesh
            GameObject env = new GameObject("Environment");
            NavMeshSurface navSurface = env.AddComponent<NavMeshSurface>();

            GameObject ground = CreatePrimitiveChild("Ground", PrimitiveType.Cube, env.transform, new Vector3(0f, -0.5f, 0f), new Vector3(100f, 1f, 100f), groundMat);
            ground.isStatic = true;

            // Perimeter walls
            CreateStaticObstacle("WallNorth", env.transform, new Vector3(0f, 2.5f, 50f), new Vector3(100f, 5f, 1f), coverMat);
            CreateStaticObstacle("WallSouth", env.transform, new Vector3(0f, 2.5f, -50f), new Vector3(100f, 5f, 1f), coverMat);
            CreateStaticObstacle("WallEast", env.transform, new Vector3(50f, 2.5f, 0f), new Vector3(1f, 5f, 100f), coverMat);
            CreateStaticObstacle("WallWest", env.transform, new Vector3(-50f, 2.5f, 0f), new Vector3(1f, 5f, 100f), coverMat);

            // Tactical cover blocks
            CreateStaticObstacle("Cover_1", env.transform, new Vector3(-16f, 1.5f, 4f), new Vector3(6f, 3f, 2.5f), coverMat);
            CreateStaticObstacle("Cover_2", env.transform, new Vector3(16f, 1.5f, 4f), new Vector3(6f, 3f, 2.5f), coverMat);
            CreateStaticObstacle("Cover_3", env.transform, new Vector3(0f, 2f, 14f), new Vector3(8f, 4f, 3f), coverMat);
            CreateStaticObstacle("Cover_4", env.transform, new Vector3(-22f, 1.5f, 24f), new Vector3(5f, 3f, 5f), coverMat);
            CreateStaticObstacle("Cover_5", env.transform, new Vector3(22f, 1.5f, 24f), new Vector3(5f, 3f, 5f), coverMat);
            CreateStaticObstacle("Cover_6", env.transform, new Vector3(0f, 1.5f, -8f), new Vector3(7f, 3f, 2f), coverMat);

            navSurface.BuildNavMesh();

            // Player Drone
            GameObject drone = (GameObject)PrefabUtility.InstantiatePrefab(dronePrefab);
            drone.transform.position = new Vector3(0f, 5f, -32f);

            // Camera Follow
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                DroneCameraFollow camFollow = mainCam.gameObject.AddComponent<DroneCameraFollow>();
                camFollow.SetTarget(drone.transform);
                mainCam.transform.position = new Vector3(0f, 9f, -41f);
                mainCam.transform.LookAt(drone.transform);
            }

            // Enemy Soldiers with Patrol Waypoints
            GameObject waypointsRoot = new GameObject("PatrolWaypoints");
            SpawnEnemyWithPatrol(enemyPrefab, waypointsRoot.transform, "Enemy_West", new[]
            {
                new Vector3(-28f, 0f, -4f),
                new Vector3(-12f, 0f, -4f),
                new Vector3(-12f, 0f, 16f),
                new Vector3(-28f, 0f, 16f)
            });

            SpawnEnemyWithPatrol(enemyPrefab, waypointsRoot.transform, "Enemy_Center", new[]
            {
                new Vector3(-8f, 0f, 22f),
                new Vector3(8f, 0f, 22f),
                new Vector3(8f, 0f, 36f),
                new Vector3(-8f, 0f, 36f)
            });

            SpawnEnemyWithPatrol(enemyPrefab, waypointsRoot.transform, "Enemy_East", new[]
            {
                new Vector3(12f, 0f, -4f),
                new Vector3(28f, 0f, -4f),
                new Vector3(28f, 0f, 16f),
                new Vector3(12f, 0f, 16f)
            });

            // Dummy Targets
            GameObject targetsRoot = new GameObject("Targets");
            Vector3[] targetPositions =
            {
                new Vector3(-24f, 0f, -16f),
                new Vector3(24f, 0f, -16f),
                new Vector3(-10f, 0f, 6f),
                new Vector3(10f, 0f, 6f),
                new Vector3(-28f, 0f, 34f),
                new Vector3(28f, 0f, 34f)
            };

            for (int i = 0; i < targetPositions.Length; i++)
            {
                GameObject target = (GameObject)PrefabUtility.InstantiatePrefab(targetPrefab);
                target.name = $"DummyTarget_{i + 1}";
                target.transform.SetParent(targetsRoot.transform);
                target.transform.position = targetPositions[i];
                target.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }

            // HUD + GameManager
            CreateHudAndGameManager();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void SpawnEnemyWithPatrol(GameObject enemyPrefab, Transform waypointsRoot, string name, Vector3[] points)
        {
            Transform[] wpTransforms = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                GameObject wp = new GameObject($"{name}_WP_{i + 1}");
                wp.transform.SetParent(waypointsRoot);
                wp.transform.position = points[i];
                wpTransforms[i] = wp.transform;
            }

            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab);
            enemy.name = name;
            enemy.transform.position = points[0];

            EnemyAI ai = enemy.GetComponent<EnemyAI>();
            SerializedObject so = new SerializedObject(ai);
            SerializedProperty wpProp = so.FindProperty("waypoints");
            wpProp.arraySize = wpTransforms.Length;
            for (int i = 0; i < wpTransforms.Length; i++)
            {
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wpTransforms[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateHudAndGameManager()
        {
            GameObject canvasGo = new GameObject("HUDCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Health Slider
            GameObject sliderGo = new GameObject("HealthSlider");
            sliderGo.transform.SetParent(canvasGo.transform, false);
            RectTransform sliderRect = sliderGo.AddComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 1f);
            sliderRect.anchorMax = new Vector2(0f, 1f);
            sliderRect.pivot = new Vector2(0f, 1f);
            sliderRect.anchoredPosition = new Vector2(30f, -30f);
            sliderRect.sizeDelta = new Vector2(320f, 28f);

            Image bgImage = sliderGo.AddComponent<Image>();
            bgImage.color = new Color(0.12f, 0.12f, 0.12f, 0.85f);

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(4f, 4f);
            fillAreaRect.offsetMax = new Vector2(-4f, -4f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRect = fill.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fillImage = fill.AddComponent<Image>();
            fillImage.color = new Color(0.2f, 0.85f, 0.4f, 1f);

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.targetGraphic = fillImage;
            slider.direction = Slider.Direction.LeftToRight;

            Text hpText = CreateHudText("HealthText", canvasGo.transform, font, new Vector2(30f, -65f), new Vector2(320f, 32f), 22, TextAnchor.MiddleLeft, Color.white, "DRONE HP: 100 / 100");
            Text enemiesText = CreateHudText("EnemiesText", canvasGo.transform, font, new Vector2(30f, -105f), new Vector2(360f, 34f), 24, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.4f), "Enemies Remaining: 3");
            Text targetsText = CreateHudText("TargetsText", canvasGo.transform, font, new Vector2(30f, -142f), new Vector2(360f, 34f), 24, TextAnchor.MiddleLeft, new Color(0.45f, 0.9f, 1f), "Targets Remaining: 6");

            Text controlsText = CreateHudText(
                "ControlsHint",
                canvasGo.transform,
                font,
                new Vector2(30f, 30f),
                new Vector2(780f, 36f),
                20,
                TextAnchor.LowerLeft,
                new Color(0.92f, 0.92f, 0.92f, 0.9f),
                "WASD: Fly | Q/E: Down/Up | Left/Right or RMB+Mouse: Turn | Space: Fire Missile | R: Restart",
                anchorBottom: true);

            GameObject statusGo = new GameObject("StatusText");
            statusGo.transform.SetParent(canvasGo.transform, false);
            RectTransform statusRect = statusGo.AddComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 0.5f);
            statusRect.anchorMax = new Vector2(0.5f, 0.5f);
            statusRect.pivot = new Vector2(0.5f, 0.5f);
            statusRect.anchoredPosition = Vector2.zero;
            statusRect.sizeDelta = new Vector2(800f, 220f);
            Text statusText = statusGo.AddComponent<Text>();
            statusText.font = font;
            statusText.fontSize = 42;
            statusText.alignment = TextAnchor.MiddleCenter;
            statusText.color = Color.white;
            statusGo.SetActive(false);

            GameObject gmGo = new GameObject("GameManager");
            GameManager gm = gmGo.AddComponent<GameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("enemiesText").objectReferenceValue = enemiesText;
            gmSo.FindProperty("targetsText").objectReferenceValue = targetsText;
            gmSo.FindProperty("statusText").objectReferenceValue = statusText;
            gmSo.FindProperty("healthSlider").objectReferenceValue = slider;
            gmSo.FindProperty("healthValueText").objectReferenceValue = hpText;
            gmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Text CreateHudText(
            string name,
            Transform parent,
            Font font,
            Vector2 anchoredPos,
            Vector2 size,
            int fontSize,
            TextAnchor alignment,
            Color color,
            string initialText,
            bool anchorBottom = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            float yAnchor = anchorBottom ? 0f : 1f;
            rect.anchorMin = new Vector2(0f, yAnchor);
            rect.anchorMax = new Vector2(0f, yAnchor);
            rect.pivot = new Vector2(0f, yAnchor);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.text = initialText;
            return text;
        }

        private static GameObject CreatePrimitiveChild(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            Quaternion? localRot = null)
        {
            GameObject child = GameObject.CreatePrimitive(type);
            child.name = name;
            UnityEngine.Object.DestroyImmediate(child.GetComponent<Collider>());
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPos;
            child.transform.localScale = localScale;
            if (localRot.HasValue)
            {
                child.transform.localRotation = localRot.Value;
            }
            child.GetComponent<Renderer>().sharedMaterial = mat;
            return child;
        }

        private static void CreateStaticObstacle(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject obs = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obs.name = name;
            obs.transform.SetParent(parent, false);
            obs.transform.position = pos;
            obs.transform.localScale = scale;
            obs.GetComponent<Renderer>().sharedMaterial = mat;
            obs.isStatic = true;
        }

        private static void GenerateAudioAssets()
        {
            WriteWav("Assets/Audio/DroneHover.wav", 44100, 1.0f, (t, _) =>
            {
                float hum = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.12f;
                float pulse = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 18f * t);
                return hum * pulse;
            });

            WriteWav("Assets/Audio/MissileLaunch.wav", 44100, 0.35f, (t, rng) =>
            {
                float env = Mathf.Exp(-t * 9f);
                float freq = Mathf.Lerp(420f, 90f, t / 0.35f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.45f;
                return (tone + noise) * env;
            });

            WriteWav("Assets/Audio/Explosion.wav", 44100, 0.8f, (t, rng) =>
            {
                float env = Mathf.Exp(-t * 4.5f);
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 35f, t / 0.8f) * t) * 0.55f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.65f;
                return (boom + noise) * env;
            });

            WriteWav("Assets/Audio/EnemyShoot.wav", 44100, 0.18f, (t, rng) =>
            {
                float env = Mathf.Exp(-t * 22f);
                float crack = Mathf.Sin(2f * Mathf.PI * 320f * t) * 0.35f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.7f;
                return (crack + noise) * env;
            });
        }

        private static void WriteWav(string assetPath, int sampleRate, float durationSeconds, Func<float, System.Random, float> sampleFunc)
        {
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSeconds);
            System.Random rng = new System.Random(assetPath.GetHashCode());

            using (FileStream fs = new FileStream(assetPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int byteRate = sampleRate * 2;
                int dataSize = sampleCount * 2;

                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataSize);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(byteRate);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(dataSize);

                for (int i = 0; i < sampleCount; i++)
                {
                    float t = (float)i / sampleRate;
                    float sample = Mathf.Clamp(sampleFunc(t, rng), -1f, 1f);
                    bw.Write((short)(sample * short.MaxValue));
                }
            }
        }
    }
}

