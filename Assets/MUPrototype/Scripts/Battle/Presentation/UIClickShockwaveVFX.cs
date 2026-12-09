using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    [DisallowMultipleComponent]
    public sealed class UIClickShockwaveVFX : MonoBehaviour
    {
        [SerializeField] GameObject shockwavePrefab;
        [SerializeField, Range(.03f, 1f)] float effectScale = .12f;
        [SerializeField, Min(.1f)] float lifetime = 1.25f;

        const int EffectLayer = 31;
        Camera effectCamera;
        RawImage output;
        RenderTexture texture;
        Material compositeMaterial;
        int textureWidth;
        int textureHeight;

        void Awake()
        {
            BuildRenderer();
        }

        void Update()
        {
            EnsureTexture();

            Vector2 position;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                position = Touchscreen.current.primaryTouch.position.ReadValue();
                PlayAt(position);
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                position = Mouse.current.position.ReadValue();
                PlayAt(position);
            }
        }

        void LateUpdate()
        {
            if (!texture) return;
            var command = new UnityEngine.Rendering.CommandBuffer { name = "Render UI Click Shockwave" };
            var bakedMeshes = new System.Collections.Generic.List<Mesh>();
            command.SetRenderTarget(texture);
            command.ClearRenderTarget(true, true, Color.clear);
            command.SetViewProjectionMatrices(effectCamera.worldToCameraMatrix, GL.GetGPUProjectionMatrix(effectCamera.projectionMatrix, true));
            foreach (var renderer in FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.gameObject.layer != EffectLayer || !renderer.sharedMaterial) continue;
                var mesh = new Mesh { name = "UIClickParticleMesh" };
#pragma warning disable 618
                renderer.BakeMesh(mesh, effectCamera, true);
#pragma warning restore 618
                if (mesh.vertexCount == 0) { Destroy(mesh); continue; }
                bakedMeshes.Add(mesh);
                command.DrawMesh(mesh, Matrix4x4.Translate(renderer.transform.position), renderer.sharedMaterial);
            }
            Graphics.ExecuteCommandBuffer(command);
            command.Release();
            for (int i = 0; i < bakedMeshes.Count; i++) Destroy(bakedMeshes[i]);
        }

        public void PlayAt(Vector2 screenPosition)
        {
            if (!shockwavePrefab) return;
            if (!effectCamera) BuildRenderer();

            var viewport = new Vector3(
                Mathf.Clamp01(screenPosition.x / Mathf.Max(1f, Screen.width)),
                1f - Mathf.Clamp01(screenPosition.y / Mathf.Max(1f, Screen.height)),
                10f);
            var world = effectCamera.ViewportToWorldPoint(viewport);
            world.z = 0f;

            var instance = Instantiate(shockwavePrefab, world, Quaternion.identity);
            instance.name = shockwavePrefab.name + "_UIClick";
            instance.transform.localScale = Vector3.one * effectScale;
            SetLayerRecursively(instance.transform, EffectLayer);

            foreach (var particle in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particle.main;
                main.loop = false;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var renderer = particle.GetComponent<ParticleSystemRenderer>();
                if (renderer) renderer.renderMode = ParticleSystemRenderMode.Billboard;
                particle.Clear(true);
                particle.Play(true);
            }

            StartCoroutine(DestroyAfter(instance, lifetime));
        }

        void BuildRenderer()
        {
            if (effectCamera) return;

            var cameraObject = new GameObject("UIClickVFXCamera");
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            effectCamera = cameraObject.AddComponent<Camera>();
            effectCamera.enabled = false;
            effectCamera.orthographic = true;
            effectCamera.orthographicSize = 5f;
            effectCamera.clearFlags = CameraClearFlags.Nothing;
            effectCamera.backgroundColor = Color.clear;
            effectCamera.cullingMask = 1 << EffectLayer;
            effectCamera.allowHDR = false;
            effectCamera.allowMSAA = false;

            var outputObject = new GameObject("UIClickVFXOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            outputObject.transform.SetParent(transform, false);
            var rect = outputObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            output = outputObject.GetComponent<RawImage>();
            output.color = Color.white;
            output.raycastTarget = false;
            var shader = Shader.Find("MUPrototype/UI/ClickVFXComposite");
            if (shader) { compositeMaterial = new Material(shader); output.material = compositeMaterial; }
            outputObject.transform.SetAsLastSibling();
            EnsureTexture();
        }

        void EnsureTexture()
        {
            int width = Mathf.Max(1, Screen.width);
            int height = Mathf.Max(1, Screen.height);
            if (texture && textureWidth == width && textureHeight == height) return;

            if (texture)
            {
                texture.Release();
                Destroy(texture);
            }

            textureWidth = width;
            textureHeight = height;
            texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            {
                name = "UIClickShockwaveRT",
                filterMode = FilterMode.Bilinear
            };
            texture.Create();
            effectCamera.aspect = width / (float)height;
            effectCamera.targetTexture = texture;
            output.texture = texture;
        }

        static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++) SetLayerRecursively(root.GetChild(i), layer);
        }

        static IEnumerator DestroyAfter(GameObject instance, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (instance) Destroy(instance);
        }

        void OnDestroy()
        {
            if (effectCamera) Destroy(effectCamera.gameObject);
            if (compositeMaterial) Destroy(compositeMaterial);
            if (!texture) return;
            texture.Release();
            Destroy(texture);
        }
    }
}
