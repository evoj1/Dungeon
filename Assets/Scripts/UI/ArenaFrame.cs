using UnityEngine;
using UnityEngine.UI;

// Поддерживаем круглую арену целиком в кадре при изменении размера окна Game.
[RequireComponent(typeof(Camera))]
public sealed class ArenaFrame : MonoBehaviour
{
    [SerializeField] private SpriteRenderer arena;
    [SerializeField] private CanvasScaler ui;
    private Camera view;
    private SpriteRenderer backdrop;
    private float lastAspect;

    private void Awake()
    {
        view = GetComponent<Camera>();
        CreateBackdrop();
        Fit();
    }

    private void LateUpdate()
    {
        if (!Mathf.Approximately(lastAspect, view.aspect)) Fit();
    }

    private void Fit()
    {
        lastAspect = Mathf.Max(.1f, view.aspect);
        float side = arena.bounds.size.y;
        view.orthographicSize = side * .5f / Mathf.Min(lastAspect,1f);
        backdrop.transform.localScale = Vector3.one * view.orthographicSize * 2 *
            Mathf.Max(1.83f, lastAspect * 1.04f);
        ui.matchWidthOrHeight = Mathf.InverseLerp(1.2f, 1.78f, lastAspect);
    }

    private void CreateBackdrop()
    {
        const int size = 104;
        // Один раз уменьшаем текстуру, чтобы боковые поля оставались размытыми.
        RenderTexture old = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        try
        {
            Graphics.Blit(arena.sprite.texture, rt);
            RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            texture.Apply(false, true);
        }
        finally
        {
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
        }
        backdrop = new GameObject("Галерея").AddComponent<SpriteRenderer>();
        backdrop.transform.SetParent(arena.transform, false);
        backdrop.sprite = Sprite.Create(texture, new Rect(0, 0, size, size),
            Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
        backdrop.sortingLayerID = arena.sortingLayerID;
        backdrop.sortingOrder = arena.sortingOrder - 1;
        backdrop.sharedMaterial = arena.sharedMaterial;
        backdrop.color = new Color(.30f, .32f, .34f, 1f);
    }

    private void OnDestroy()
    {
        if (!backdrop) return;
        Destroy(backdrop.sprite.texture);
        Destroy(backdrop.sprite);
        Destroy(backdrop.gameObject);
    }
}
