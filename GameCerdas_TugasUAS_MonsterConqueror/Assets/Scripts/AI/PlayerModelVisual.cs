using UnityEngine;

namespace MonsterConqueror.AI
{
    /// <summary>Shows the imported player model while keeping its size aligned with the capsule controller.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerModelVisual : MonoBehaviour
    {
        [SerializeField] private string resourcePath = "PlayerVisual/assasin";
        [SerializeField, Min(0.1f)] private float targetHeight = 2f;

        private void Awake()
        {
            GameObject modelPrefab = Resources.Load<GameObject>(resourcePath);
            if (modelPrefab == null)
            {
                Debug.LogError($"PlayerModelVisual: model was not found at Resources/{resourcePath}.", this);
                return;
            }

            GameObject visual = Instantiate(modelPrefab, transform);
            visual.name = "EzioVisual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogError("PlayerModelVisual: imported model has no renderers.", this);
                return;
            }

            Bounds bounds = GetCombinedBounds(renderers);
            if (bounds.size.y <= 0.001f)
            {
                Debug.LogError("PlayerModelVisual: imported model has invalid height.", this);
                return;
            }

            float scale = targetHeight * transform.lossyScale.y / bounds.size.y;
            visual.transform.localScale = Vector3.one * scale;
            bounds = GetCombinedBounds(renderers);
            Vector3 localCenter = transform.InverseTransformPoint(bounds.center);
            visual.transform.localPosition -= localCenter;
            // Awake can run before or after the spawner applies the half-scale capsule.
            float localHeight = bounds.size.y / transform.lossyScale.y;
            visual.transform.localPosition += Vector3.up * ((localHeight - targetHeight) * .5f - .05f);

            MeshRenderer oldRenderer = GetComponent<MeshRenderer>();
            if (oldRenderer != null) oldRenderer.enabled = false;
        }

        private static Bounds GetCombinedBounds(Renderer[] renderers)
        {
            // Imported animation bounds can include empty space below the feet.
            var baked = new Mesh();
            Bounds bounds = default;
            bool first = true;
            foreach (var renderer in renderers)
            {
                if (renderer is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    skin.BakeMesh(baked, false);
                    foreach (Vector3 point in baked.vertices)
                    {
                        // The baked vertices already contain the skin scale.
                        Vector3 world = skin.transform.position + skin.transform.rotation * point;
                        if (first) bounds = new Bounds(world, Vector3.zero);
                        else bounds.Encapsulate(world);
                        first = false;
                    }
                }
                else
                {
                    if (first) bounds = renderer.bounds;
                    else bounds.Encapsulate(renderer.bounds);
                    first = false;
                }
            }
            Destroy(baked);
            return bounds;
        }
    }
}
