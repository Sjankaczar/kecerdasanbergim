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

            float scale = targetHeight / bounds.size.y;
            visual.transform.localScale = Vector3.one * scale;
            bounds = GetCombinedBounds(renderers);
            Vector3 localCenter = transform.InverseTransformPoint(bounds.center);
            visual.transform.localPosition -= localCenter;

            MeshRenderer oldRenderer = GetComponent<MeshRenderer>();
            if (oldRenderer != null) oldRenderer.enabled = false;
        }

        private static Bounds GetCombinedBounds(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
    }
}
