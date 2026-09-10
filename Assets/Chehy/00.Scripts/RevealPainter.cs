using UnityEngine;

public class RevealPainter : MonoBehaviour
{
     [Header("References")]
     
     [Header("Player Shadow Fade")]

     [Tooltip("플레이어 주변 그림자가 연해지는 거리")]
     [SerializeField]
     [Min(0.01f)]
     private float nearRadius = 5f;

     [Tooltip("플레이어 바로 주변의 그림자 투명도")]
     [SerializeField]
     [Range(0f, 1f)]
     private float nearShadowAlpha = 0.25f;

    [Tooltip("움직이는 플레이어")]
    [SerializeField]
    private Transform player;

    [Tooltip("그림자 머티리얼이 적용된 Quad의 Renderer")]
    [SerializeField]
    private Renderer shadowRenderer;

    [Tooltip("RevealPaint Shader")]
    [SerializeField]
    private Shader paintShader;

    [Header("Brush")]

    [Tooltip("플레이어 주변에서 밝힐 월드 반경")]
    [SerializeField]
    [Min(0.01f)]
    private float brushRadius = 2f;

    [Tooltip("원의 가장자리가 부드러워지는 범위")]
    [SerializeField]
    [Min(0f)]
    private float brushSoftness = 0.5f;

    [Tooltip("한 프레임에 사용할 수 있는 최대 Brush 개수")]
    [SerializeField]
    [Min(1)]
    private int maxStampsPerFrame = 64;

    [Header("Render Texture")]

    [SerializeField]
    [Min(128)]
    private int textureSize = 1024;

    private static readonly int RevealMaskId =
        Shader.PropertyToID("_RevealMask");

    private static readonly int BrushUvId =
        Shader.PropertyToID("_BrushUV");

    private static readonly int BrushRadiusId =
        Shader.PropertyToID("_BrushRadius");

    private static readonly int BrushSoftnessId =
        Shader.PropertyToID("_BrushSoftness");

    private static readonly int MapSizeId =
        Shader.PropertyToID("_MapSize");
    
    private static readonly int PlayerUvId =
        Shader.PropertyToID("_PlayerUV");

    private static readonly int NearRadiusId =
        Shader.PropertyToID("_NearRadius");

    private static readonly int NearShadowAlphaId =
        Shader.PropertyToID("_NearShadowAlpha");

    private Material paintMaterial;
    private Material shadowMaterial;

    private RenderTexture currentMask;
    private RenderTexture nextMask;

    private Vector3 previousPlayerPosition;
    private bool hasPreviousPosition;

    private void Awake()
    {
        if (player == null ||
            shadowRenderer == null ||
            paintShader == null)
        {
            Debug.LogError(
                "RevealPainter의 Player, Shadow Renderer, Paint Shader를 연결하셈.",
                this);

            enabled = false;
            return;
        }

        CreateMaterials();
        CreateRenderTextures();
        ClearRenderTextures();

        previousPlayerPosition = player.position;
        hasPreviousPosition = true;

        PaintAt(player.position);
    }

    private void Update()
    {
        if (!hasPreviousPosition)
        {
            previousPlayerPosition = player.position;
            hasPreviousPosition = true;
        }

        PaintBetween(
            previousPlayerPosition,
            player.position);

        previousPlayerPosition = player.position;

        UpdatePlayerShadow();
    }

    private void CreateMaterials()
    {
       
        paintMaterial = new Material(paintShader);

  
        shadowMaterial = shadowRenderer.material;
    }

    private void CreateRenderTextures()
    {
        currentMask = CreateMask("Reveal Mask A");
        nextMask = CreateMask("Reveal Mask B");

      
        shadowMaterial.SetTexture(
            RevealMaskId,
            currentMask);
    }

    private RenderTexture CreateMask(string textureName)
    {
        RenderTexture mask = new RenderTexture(
            textureSize,
            textureSize,
            0,
            RenderTextureFormat.ARGB32);

        mask.name = textureName;
        mask.filterMode = FilterMode.Bilinear;
        mask.wrapMode = TextureWrapMode.Clamp;
        mask.useMipMap = false;
        mask.autoGenerateMips = false;

        mask.Create();

        return mask;
    }

    private void ClearRenderTextures()
    {
        ClearRenderTexture(currentMask);
        ClearRenderTexture(nextMask);
    }

    private static void ClearRenderTexture(
        RenderTexture renderTexture)
    {
        RenderTexture previous =
            RenderTexture.active;

        RenderTexture.active = renderTexture;
        
        GL.Clear(
            true,
            true,
            Color.black);

        RenderTexture.active = previous;
    }

    private void PaintBetween(
        Vector3 startPosition,
        Vector3 endPosition)
    {
        float distance = Vector2.Distance(
            new Vector2(startPosition.x, startPosition.y),
            new Vector2(endPosition.x, endPosition.y));

      
        float stampSpacing =
            Mathf.Max(brushRadius * 0.5f, 0.01f);

        int stampCount =
            Mathf.CeilToInt(distance / stampSpacing);

        stampCount = Mathf.Clamp(
            stampCount,
            1,
            maxStampsPerFrame);

        for (int index = 1; index <= stampCount; index++)
        {
            float progress =
                index / (float)stampCount;

            Vector3 stampPosition = Vector3.Lerp(
                startPosition,
                endPosition,
                progress);

            PaintAt(stampPosition);
        }
    }

    private void PaintAt(Vector3 worldPosition)
    {
        Vector2 brushUv =
            WorldToUv(worldPosition);

        Vector2 mapSize = new Vector2(
            shadowRenderer.transform.TransformVector(Vector3.right).magnitude,
            shadowRenderer.transform.TransformVector(Vector3.up).magnitude
        );

        paintMaterial.SetVector(
            BrushUvId,
            brushUv);

        paintMaterial.SetFloat(
            BrushRadiusId,
            brushRadius);

        paintMaterial.SetFloat(
            BrushSoftnessId,
            brushSoftness);

        paintMaterial.SetVector(
            MapSizeId,
            mapSize);

    
        Graphics.Blit(
            currentMask,
            nextMask,
            paintMaterial);
        
        (currentMask, nextMask) =
            (nextMask, currentMask);

        shadowMaterial.SetTexture(
            RevealMaskId,
            currentMask);
    }

    private Vector2 WorldToUv(Vector3 worldPosition)
    {
        Vector3 localPosition =
            shadowRenderer.transform.InverseTransformPoint(worldPosition);

        return new Vector2(
            localPosition.x + 0.5f,
            localPosition.y + 0.5f
        );
    }

    private void OnDestroy()
    {
        ReleaseRenderTexture(currentMask);
        ReleaseRenderTexture(nextMask);

        if (paintMaterial != null)
        {
            Destroy(paintMaterial);
        }

        if (shadowMaterial != null)
        {
            Destroy(shadowMaterial);
        }
    }

    private static void ReleaseRenderTexture(
        RenderTexture renderTexture)
    {
        if (renderTexture == null)
        {
            return;
        }

        renderTexture.Release();
        Destroy(renderTexture);
    }
    
    private void UpdatePlayerShadow()
    {
        Vector2 playerUv = WorldToUv(player.position);

        Vector2 overlaySize = new Vector2(
            shadowRenderer.transform.TransformVector(Vector3.right).magnitude,
            shadowRenderer.transform.TransformVector(Vector3.up).magnitude
        );

        shadowMaterial.SetVector(
            PlayerUvId,
            playerUv);

        shadowMaterial.SetFloat(
            NearRadiusId,
            nearRadius);

        shadowMaterial.SetFloat(
            NearShadowAlphaId,
            nearShadowAlpha);

        shadowMaterial.SetVector(
            MapSizeId,
            overlaySize);
    }
}
