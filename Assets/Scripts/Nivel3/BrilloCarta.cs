using UnityEngine;
using UnityEngine.UI;

namespace FluxLab
{
    /// <summary>
    /// Brillo animado de una carta de ingrediente.
    /// Usa una textura de caída LINEAL (no cuadrática) para que el resplandor sea muy visible
    /// incluso en los bordes de la carta, sin necesidad de Mask ni Shader.
    /// </summary>
    public class BrilloCarta : MonoBehaviour
    {
        static Sprite luzLineal;

        Image glowBorde;
        Image glowGema;
        Color color;
        float fase;

        public static void Crear(Transform carta, float anchoCarta, float altoCarta, Color color)
        {
            var go = new GameObject("BrilloCarta", typeof(RectTransform));
            go.transform.SetParent(carta, false);
            var r = go.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = Vector2.zero;
            go.transform.SetAsFirstSibling(); // detrás de Gema, texto y chispas

            var bc = go.AddComponent<BrilloCarta>();
            bc.color = color;
            bc.fase = Random.Range(0f, 6.28f);

            Sprite suave = LuzLineal();

            // Halo exterior — más grande que la carta para que el borde brille
            bc.glowBorde = Img(go.transform, "GlowBorde", suave, Vector2.zero,
                new Vector2(anchoCarta * 1.9f, altoCarta * 1.9f));

            // Resplandor concentrado en la gema (centro de carta + 18 unidades arriba)
            bc.glowGema = Img(go.transform, "GlowGema", suave,
                new Vector2(0f, 18f), new Vector2(170f, 170f));
        }

        /// <summary>Círculo con caída LINEAL: visible hasta el borde sin desvanecerse bruscamente.</summary>
        public static Sprite LuzLineal()
        {
            if (luzLineal != null) return luzLineal;
            const int lado = 64;
            var tex = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode   = TextureWrapMode.Clamp;
            float radio  = (lado - 1) * 0.5f;
            var   centro = new Vector2(radio, radio);
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), centro) / radio;
                    // Lineal: mucho más visible en los bordes que la cuadrática (1-d)*(1-d)
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            luzLineal = Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 100f);
            return luzLineal;
        }

        static Image Img(Transform padre, string nombre, Sprite sprite, Vector2 pos, Vector2 tam)
        {
            var go2 = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go2.transform.SetParent(padre, false);
            var img = go2.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = tam;
            img.color = new Color(1f, 1f, 1f, 0f); // Update lo anima
            return img;
        }

        void Update()
        {
            float t = Time.time;
            float lenta  = 0.5f + 0.5f * Mathf.Sin(t * 1.3f + fase);
            float rapida = 0.5f + 0.5f * Mathf.Sin(t * 2.6f + fase + 1.5f);

            // Borde: alpha alto para que se note claramente alrededor de la carta
            if (glowBorde != null)
                glowBorde.color = new Color(color.r, color.g, color.b, 0.46f + 0.19f * lenta);

            // Gema: más intenso y parpadeante
            if (glowGema != null)
                glowGema.color = new Color(color.r, color.g, color.b, 0.68f + 0.22f * rapida);
        }
    }
}
