using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FluxLab.Nivel5
{
    /// <summary>
    /// Ambiente épico del Caldero Mayor (Nivel 5):
    /// lluvia ascendente de 120 chispas y pedazos de fuego por toda la sala,
    /// lenguas de fuego en la base, resplandor de calor y antorchas ardientes.
    /// </summary>
    public class CalderoMayorVivo : MonoBehaviour
    {
        struct ParticulaFuego
        {
            public RectTransform rect;
            public Image imagen;
            public Vector2 velocidad;
            public float fase;
            public float frecuenciaViento;
            public float amplitudViento;
            public float vida;
            public float duracion;
            public float tamanoBase;
            public int tipo; // 0 = chispa/brasa voladora, 1 = lengua de fuego, 2 = vapor caldero
        }

        struct LuzFuego
        {
            public Image imagen;
            public Color colorBase;
            public float fase;
        }

        readonly List<LuzFuego> lucesFuego = new List<LuzFuego>();
        readonly List<ParticulaFuego> particulas = new List<ParticulaFuego>();
        Image circuloSuelo;
        Image auraCaldero;
        Image calorInferior;
        Sprite spriteChispa;

        public void Construir()
        {
            Sprite luzSuave = Nivel3UI.LuzSuave();
            spriteChispa = CrearSpriteChispa();
            float escala = FondoNivel5.Escala;

            // 1. Resplandor general de calor/incendio en la parte baja de la sala
            calorInferior = CrearImagen("CalorIncendio", luzSuave, new Vector2(0f, -380f),
                new Vector2(2100f, 680f), new Color(1f, 0.34f, 0.06f, 0.26f));

            // 2. Círculo rúnico ardiente en el suelo bajo el caldero
            Vector2 posCirculo = FondoNivel5.ACanvas(840f, 775f);
            circuloSuelo = CrearImagen("CirculoMaestro", luzSuave, posCirculo, new Vector2(680f, 170f) * escala,
                new Color(1f, 0.55f, 0.12f, 0.32f));

            // 3. Resplandor verde mágico sobre la boca del Caldero Mayor
            Vector2 posBoca = FondoNivel5.ACanvas(FondoNivel5.Datos.bocaDibujo.x, FondoNivel5.Datos.bocaDibujo.y);
            auraCaldero = CrearImagen("AuraCalderoMayor", luzSuave, posBoca + new Vector2(0f, 16f),
                new Vector2(380f, 160f) * escala, new Color(0.35f, 1f, 0.35f, 0.34f));

            // 4. Llamas y halos intensos en antorchas, faroles y velas
            Vector3[] puntosLuz =
            {
                new Vector3(632f, 375f, 115f),  // Antorcha izquierda
                new Vector3(795f, 425f, 85f),   // Antorcha fondo
                new Vector3(1095f, 375f, 115f), // Antorcha derecha
                new Vector3(612f, 195f, 90f),   // Farol colgante izquierdo
                new Vector3(725f, 300f, 90f),   // Farol colgante centro
                new Vector3(1240f, 225f, 95f),  // Farol colgante derecho
                new Vector3(185f, 695f, 85f),   // Vela mesa izquierda
                new Vector3(1445f, 515f, 80f)   // Vela mesa derecha
            };

            for (int i = 0; i < puntosLuz.Length; i++)
            {
                Vector2 p = FondoNivel5.ACanvas(puntosLuz[i].x, puntosLuz[i].y);
                float r = puntosLuz[i].z * escala;
                Color col = new Color(1f, 0.52f, 0.12f, 0.44f);
                var img = CrearImagen("LlamaFoco_" + i, luzSuave, p, new Vector2(r * 2f, r * 2f), col);
                lucesFuego.Add(new LuzFuego
                {
                    imagen = img,
                    colorBase = col,
                    fase = i * 1.37f
                });
            }

            // 5. Lenguas de fuego subiendo desde el suelo y bordes (20 llamas)
            for (int i = 0; i < 20; i++)
            {
                var img = CrearImagen("LenguaFuego_" + i, luzSuave, Vector2.zero, new Vector2(120f, 220f),
                    new Color(1f, 0.42f, 0.08f, 0.35f));
                var p = new ParticulaFuego
                {
                    rect = img.rectTransform,
                    imagen = img,
                    tipo = 1
                };
                ReiniciarParticula(ref p, true);
                particulas.Add(p);
            }

            // 6. Vapor esmeralda subiendo desde el caldero (8 nubes)
            for (int i = 0; i < 8; i++)
            {
                var img = CrearImagen("VaporCaldero_" + i, luzSuave, posBoca, new Vector2(95f, 95f),
                    new Color(0.38f, 0.95f, 0.42f, 0f));
                var p = new ParticulaFuego
                {
                    rect = img.rectTransform,
                    imagen = img,
                    tipo = 2
                };
                ReiniciarParticula(ref p, true);
                particulas.Add(p);
            }

            // 7. Pedacitos de fuego y brasas volando por TODA la pantalla (120 chispas)
            for (int i = 0; i < 120; i++)
            {
                var img = CrearImagen("PedacitoFuego_" + i, spriteChispa, Vector2.zero, new Vector2(18f, 28f),
                    new Color(1f, 0.75f, 0.25f, 1f));
                var p = new ParticulaFuego
                {
                    rect = img.rectTransform,
                    imagen = img,
                    tipo = 0
                };
                ReiniciarParticula(ref p, true);
                particulas.Add(p);
            }
        }

        void Update()
        {
            float t = Time.time;

            if (calorInferior != null)
            {
                float oleada = 0.22f + 0.09f * Mathf.Sin(t * 3.4f) + 0.04f * Mathf.Sin(t * 7.1f);
                calorInferior.color = new Color(1f, 0.34f, 0.06f, oleada);
            }

            if (circuloSuelo != null)
            {
                float pulso = 0.26f + 0.12f * Mathf.Sin(t * 2.8f);
                circuloSuelo.color = new Color(1f, 0.56f, 0.14f, pulso);
                circuloSuelo.rectTransform.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(t * 2.8f));
            }

            if (auraCaldero != null)
            {
                float brilla = 0.26f + 0.12f * Mathf.Sin(t * 3.2f);
                auraCaldero.color = new Color(0.38f, 1f, 0.35f, brilla);
            }

            for (int i = 0; i < lucesFuego.Count; i++)
            {
                var l = lucesFuego[i];
                float parpadeo = Mathf.Sin(t * 8.5f + l.fase) * 0.6f + Mathf.Sin(t * 15.3f + l.fase * 2f) * 0.4f;
                Color c = l.colorBase;
                c.a = Mathf.Clamp(l.colorBase.a + parpadeo * 0.14f, 0.18f, 0.68f);
                l.imagen.color = c;
                float esc = 1f + parpadeo * 0.10f;
                l.imagen.rectTransform.localScale = new Vector3(esc, esc * 1.12f, 1f);
            }

            for (int i = 0; i < particulas.Count; i++)
            {
                var p = particulas[i];
                p.vida += Time.deltaTime;
                if (p.vida >= p.duracion)
                {
                    ReiniciarParticula(ref p, false);
                    particulas[i] = p;
                    continue;
                }

                float k = p.vida / p.duracion;
                float vientoX = Mathf.Sin(t * p.frecuenciaViento + p.fase) * p.amplitudViento;
                Vector2 velActual = new Vector2(p.velocidad.x + vientoX, p.velocidad.y);
                p.rect.anchoredPosition += velActual * Time.deltaTime;

                if (p.tipo == 2)
                {
                    // Vapor del caldero
                    float fade = Mathf.Sin(k * Mathf.PI);
                    Color c = p.imagen.color;
                    c.a = 0.22f * fade;
                    p.imagen.color = c;
                    float esc = Mathf.Lerp(0.65f, 1.50f, k);
                    p.rect.localScale = new Vector3(esc, esc, 1f);
                }
                else if (p.tipo == 1)
                {
                    // Lenguas de fuego en la base
                    float fade = Mathf.Sin(k * Mathf.PI);
                    Color col = Color.Lerp(new Color(1f, 0.62f, 0.12f, 1f), new Color(0.95f, 0.18f, 0.03f, 1f), k);
                    col.a = 0.34f * fade;
                    p.imagen.color = col;
                    float ancho = p.tamanoBase * Mathf.Lerp(1.1f, 0.45f, k);
                    float alto = p.tamanoBase * Mathf.Lerp(1.6f, 2.6f, k);
                    p.rect.sizeDelta = new Vector2(ancho, alto);
                }
                else
                {
                    // Pedacitos de fuego voladores
                    float angulo = Mathf.Atan2(velActual.y, velActual.x) * Mathf.Rad2Deg - 90f;
                    p.rect.localRotation = Quaternion.Euler(0f, 0f, angulo);

                    Color blancoCaliente = new Color(1f, 0.96f, 0.65f, 1f);
                    Color naranjaFuego = new Color(1f, 0.46f, 0.06f, 1f);
                    Color rojoBrasa = new Color(0.90f, 0.12f, 0.02f, 1f);

                    Color col = k < 0.40f
                        ? Color.Lerp(blancoCaliente, naranjaFuego, k / 0.40f)
                        : Color.Lerp(naranjaFuego, rojoBrasa, (k - 0.40f) / 0.60f);

                    float destello = 0.75f + 0.25f * Mathf.Sin(t * 20f + p.fase);
                    float fade = Mathf.Clamp01(k * 7f) * (1f - Mathf.Pow(k, 1.7f));
                    col.a = fade * destello;
                    p.imagen.color = col;

                    float esc = p.tamanoBase * Mathf.Lerp(1.25f, 0.38f, k);
                    p.rect.sizeDelta = new Vector2(esc, esc * 1.85f);
                }

                particulas[i] = p;
            }
        }

        void ReiniciarParticula(ref ParticulaFuego p, bool aleatorioInicial)
        {
            p.fase = Random.Range(0f, 6.28f);

            if (p.tipo == 2)
            {
                Vector2 posBoca = FondoNivel5.ACanvas(FondoNivel5.Datos.bocaDibujo.x, FondoNivel5.Datos.bocaDibujo.y);
                p.duracion = Random.Range(2.4f, 3.8f);
                p.vida = aleatorioInicial ? Random.Range(0f, p.duracion) : 0f;
                p.rect.anchoredPosition = posBoca + new Vector2(Random.Range(-85f, 85f), Random.Range(-5f, 15f));
                p.velocidad = new Vector2(Random.Range(-8f, 8f), Random.Range(38f, 62f));
                p.frecuenciaViento = 2.2f;
                p.amplitudViento = 16f;
            }
            else if (p.tipo == 1)
            {
                p.duracion = Random.Range(1.2f, 2.2f);
                p.vida = aleatorioInicial ? Random.Range(0f, p.duracion) : 0f;
                float x = Random.Range(-920f, 920f);
                float y = Random.Range(-520f, -320f);
                p.rect.anchoredPosition = new Vector2(x, y);
                p.velocidad = new Vector2(Random.Range(-22f, 22f), Random.Range(95f, 175f));
                p.frecuenciaViento = Random.Range(3f, 5f);
                p.amplitudViento = Random.Range(25f, 45f);
                p.tamanoBase = Random.Range(95f, 165f);
            }
            else
            {
                p.duracion = Random.Range(2.2f, 4.6f);
                p.vida = aleatorioInicial ? Random.Range(0f, p.duracion) : 0f;

                // Nacen por todo lo ancho desde la parte baja y media de la pantalla
                float x = Random.Range(-960f, 960f);
                float y = aleatorioInicial
                    ? Random.Range(-540f, 520f)
                    : Random.Range(-560f, -220f);

                p.rect.anchoredPosition = new Vector2(x, y);
                p.velocidad = new Vector2(Random.Range(-35f, 45f), Random.Range(95f, 215f));
                p.frecuenciaViento = Random.Range(2.2f, 5.5f);
                p.amplitudViento = Random.Range(40f, 95f);
                p.tamanoBase = Random.Range(10f, 24f);
            }
        }

        Image CrearImagen(string nombre, Sprite sprite, Vector2 pos, Vector2 tamano, Color color)
        {
            var img = Nivel3UI.Imagen(transform, nombre, sprite, pos, tamano);
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Sprite CrearSpriteChispa()
        {
            const int w = 24;
            const int h = 36;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / cx;
                    float dy = (y - cy) / cy;
                    float dist = Mathf.Sqrt(dx * dx * 1.35f + dy * dy);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
