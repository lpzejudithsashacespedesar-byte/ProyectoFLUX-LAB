using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FluxLab
{
    // Comparte la interfaz de poderes. El controlador de cada nivel decide cómo aplicar el efecto.
    public sealed class BarraPoderes
    {
        readonly MonoBehaviour host;
        public LogrosJuego.Inventario Inventario { get; private set; }

        GameObject barraPoderes;
        RectTransform[] anclasPoder;
        Image[] fondoPoder;
        Image[] lucesPoder;
        Image[] candadoPoder;
        Text[] marcaPoder;
        Text avisoPoder;
        float poderesDesde;
        int cartelId;

        public BarraPoderes(MonoBehaviour host, Transform parent, Vector2 centro, float escala, System.Action<LogrosJuego.Poder> usar, Vector2 posicionAviso, bool anclarIzquierda = false)
        {
            this.host = host;
            barraPoderes = new GameObject("Poderes", typeof(RectTransform));
            barraPoderes.transform.SetParent(parent, false);
            var raiz = barraPoderes.GetComponent<RectTransform>();
            raiz.anchorMin = raiz.anchorMax = new Vector2(anclarIzquierda ? 0f : 0.5f, 0.5f);
            raiz.pivot = new Vector2(0.5f, 0.5f);
            raiz.anchoredPosition = centro;
            raiz.localScale = Vector3.one * escala;
            raiz.sizeDelta = new Vector2(140f, 640f);

            string[] artes = { "poder_mirada", "poder_lento", "poder_pista", "poder_deshacer", "poder_escudo" };
            anclasPoder = new RectTransform[artes.Length];
            fondoPoder = new Image[artes.Length];
            lucesPoder = new Image[artes.Length];
            candadoPoder = new Image[artes.Length];
            marcaPoder = new Text[artes.Length];
            Sprite candado = Nivel3UI.SpriteUI("poder_cerrado");
            for (int i = 0; i < artes.Length; i++)
            {
                int indice = i;
                float y = 236f - i * 118f;
                var anclaGo = new GameObject("Poder" + i, typeof(RectTransform));
                anclaGo.transform.SetParent(raiz, false);
                var ancla = anclaGo.GetComponent<RectTransform>();
                ancla.anchorMin = ancla.anchorMax = new Vector2(0.5f, 0.5f);
                ancla.anchoredPosition = new Vector2(0f, y);
                ancla.sizeDelta = new Vector2(112f, 112f);
                ancla.localScale = Vector3.zero;
                anclasPoder[i] = ancla;

                var luz = Nivel3UI.Imagen(ancla, "Brillo", Nivel3UI.LuzSuave(), Vector2.zero, new Vector2(148f, 148f));
                luz.color = new Color(1f, 0.86f, 0.45f, 0f);
                lucesPoder[i] = luz;

                Sprite arte = Nivel3UI.SpriteUI(artes[i]);
                if (arte == null)
                    arte = Nivel3UI.SpriteUI("boton_cuadrado");
                var boton = Nivel3UI.Imagen(ancla, "Medalla", arte, Vector2.zero, new Vector2(112f, 112f), true);
                boton.raycastTarget = true;
                var click = boton.gameObject.AddComponent<Button>();
                click.targetGraphic = boton;
                click.navigation = new Navigation { mode = Navigation.Mode.None };
                var colores = click.colors;
                colores.highlightedColor = new Color(1f, 0.95f, 0.82f, 1f);
                colores.pressedColor = new Color(0.75f, 0.62f, 0.45f, 1f);
                colores.fadeDuration = 0.06f;
                click.colors = colores;
                click.onClick.AddListener(() => usar((LogrosJuego.Poder)indice));
                boton.gameObject.AddComponent<HoverScale>().scale = 1.06f;
                fondoPoder[i] = boton;

                if (candado != null)
                    candadoPoder[i] = Nivel3UI.Imagen(ancla, "Candado", candado, new Vector2(30f, -30f), new Vector2(42f, 42f), true);

                var fondoMarca = Nivel3UI.Imagen(ancla, "Marca", Nivel3UI.LuzSuave(), new Vector2(34f, -34f), new Vector2(42f, 42f));
                fondoMarca.color = new Color(0.16f, 0.08f, 0.04f, 0.92f);
                marcaPoder[i] = Nivel3UI.Texto(fondoMarca.transform, "", 22, Nivel3UI.Hex("#fff6ea"), Vector2.zero, new Vector2(40f, 30f), TextAnchor.MiddleCenter, true);
            }

            avisoPoder = Nivel3UI.Texto(parent, "", 42, Nivel3UI.Hex("#fff6ea"), posicionAviso, new Vector2(900f, 80f), TextAnchor.MiddleCenter, true);
            Ocultar();
        }

        /// <summary>
        /// Inicializa el inventario del tipo de partida y vuelve visible la barra.
        /// </summary>
        public void Mostrar(bool practica = false)
        {
            Inventario = new LogrosJuego.Inventario(practica);
            poderesDesde = Time.unscaledTime;
            avisoPoder.gameObject.SetActive(false);
            barraPoderes.SetActive(true);
            Refrescar(false);
        }

        public void Ocultar()
        {
            cartelId++;
            avisoPoder.gameObject.SetActive(false);
            barraPoderes.SetActive(false);
        }

        public void Avisar(string frase) => host.StartCoroutine(MostrarAviso(frase));

        /// <summary>
        /// Comprueba si se puede gastar el poder y muestra un mensaje si está bloqueado, agotado o ya activo.
        /// </summary>
        public bool Comprobar(LogrosJuego.Poder poder, bool escudoArmado)
        {
            if (!Inventario.Disponible(poder))
                Avisar(LogrosJuego.Todos[(int)poder].como);
            else if (poder == LogrosJuego.Poder.Escudo && escudoArmado)
                Avisar("El escudo protege la próxima equivocación");
            else if (Inventario.Cargas(poder) == 0)
                Avisar("Ya gastaste las cargas de este poder");
            else
                return true;

            return false;
        }

        /// <summary>
        /// Actualiza los iconos, los indicadores y las cargas visibles a partir del inventario.
        /// </summary>
        public void Refrescar(bool escudoArmado)
        {
            for (int i = 0; i < fondoPoder.Length; i++)
            {
                var poder = (LogrosJuego.Poder)i;
                bool abierto = Inventario.Disponible(poder);
                int cargas = Inventario.Cargas(poder);
                bool armado = poder == LogrosJuego.Poder.Escudo && escudoArmado;
                bool cargado = cargas > 0 || armado;
                fondoPoder[i].color = !abierto
                    ? new Color(0.38f, 0.34f, 0.3f, 1f)
                    : cargado ? Color.white : new Color(0.55f, 0.5f, 0.46f, 1f);
                if (lucesPoder[i] != null && !cargado)
                    lucesPoder[i].color = new Color(1f, 0.86f, 0.45f, 0f);
                if (candadoPoder != null && candadoPoder[i] != null)
                    candadoPoder[i].gameObject.SetActive(!abierto);
                if (marcaPoder != null && marcaPoder[i] != null)
                {
                    marcaPoder[i].transform.parent.gameObject.SetActive(abierto);
                    marcaPoder[i].text = cargas.ToString();
                }
            }
        }

        public void Animar(bool escudoArmado)
        {
            if (!barraPoderes.activeSelf)
                return;

            float edad = Time.unscaledTime - poderesDesde;
            for (int i = 0; i < anclasPoder.Length; i++)
            {
                if (edad < 0.85f)
                    anclasPoder[i].localScale = Vector3.one * SalidaSuave((edad - i * 0.07f) / 0.38f);

                var poder = (LogrosJuego.Poder)i;
                bool cargado = Inventario.Cargas(poder) > 0 || (poder == LogrosJuego.Poder.Escudo && escudoArmado);
                if (!cargado || lucesPoder[i] == null)
                    continue;
                float pulso = 0.22f + Mathf.Sin(Time.unscaledTime * 2.6f + i) * 0.12f;
                lucesPoder[i].color = new Color(1f, 0.86f, 0.4f, pulso);
                float lado = 150f + Mathf.Sin(Time.unscaledTime * 2.6f + i) * 12f;
                lucesPoder[i].rectTransform.sizeDelta = new Vector2(lado, lado);
            }
        }

        // El identificador permite que un aviso nuevo sustituya al anterior sin que su animación lo oculte.
        IEnumerator MostrarAviso(string frase)
        {
            if (avisoPoder == null)
                yield break;

            int id = ++cartelId;
            avisoPoder.text = frase;
            avisoPoder.gameObject.SetActive(true);
            float t = 0f;
            while (t < 1.7f && id == cartelId)
            {
                t += Time.unscaledDeltaTime;
                float entrada = SalidaSuave(t / 0.32f);
                avisoPoder.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, entrada);
                var color = avisoPoder.color;
                color.a = t < 1.2f ? 1f : Mathf.Clamp01(1f - (t - 1.2f) / 0.5f);
                avisoPoder.color = color;
                yield return null;
            }

            if (id == cartelId)
                avisoPoder.gameObject.SetActive(false);
        }

        static float SalidaSuave(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}
