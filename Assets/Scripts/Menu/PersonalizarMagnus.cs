using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FluxLab
{
    /// <summary>
    /// Vestidor de Magnus. Pelo, color de túnica, accesorios y efectos.
    /// Algunas piezas se abren al subir el nivel del taller.
    /// </summary>
    public class PersonalizarMagnus : MonoBehaviour
    {
        struct Pieza
        {
            public string nombre;
            public int nivel;
            public Color color;
            public string icono;
        }

        static readonly Pieza[] Pelos =
        {
            new Pieza { nombre = "Clásico", nivel = 1, color = new Color(0f, 0f, 0f, 0f) },
            new Pieza { nombre = "Castaño", nivel = 1, color = Hex("#8a5a32") },
            new Pieza { nombre = "Rubio", nivel = 2, color = Hex("#e2b34a") },
            new Pieza { nombre = "Rojizo", nivel = 3, color = Hex("#c4483a") },
            new Pieza { nombre = "Canoso", nivel = 4, color = Hex("#e4ddd4") }
        };

        static readonly Pieza[] TunicaColores =
        {
            new Pieza { nombre = "Oscuro\nOriginal", nivel = 1, color = Hex("#3c3842") },
            new Pieza { nombre = "Rojo\nRubí", nivel = 1, color = Hex("#d64545") },
            new Pieza { nombre = "Azul\nZafiro", nivel = 1, color = Hex("#3a78d8") },
            new Pieza { nombre = "Amarillo\nEstrella", nivel = 1, color = Hex("#e2b53a") },
            new Pieza { nombre = "Verde\nEsmeralda", nivel = 2, color = Hex("#3ea86a") },
            new Pieza { nombre = "Naranja\nÁmbar", nivel = 3, color = Hex("#e07a2a") }
        };

        static readonly Pieza[] Accesorios =
        {
            new Pieza { nombre = "Ninguno", nivel = 1 },
            new Pieza { nombre = "Frasco arcano", nivel = 1, icono = "frasco_morado" },
            new Pieza { nombre = "Capa violeta", nivel = 3, icono = "capa" },
            new Pieza { nombre = "Medallón rubí", nivel = 4, icono = "gem_red_circle" },
            new Pieza { nombre = "Broche lunar", nivel = 2, icono = "gem_orange_crescent" },
            new Pieza { nombre = "Amuleto verde", nivel = 5, icono = "gem_green_square" }
        };

        static readonly Pieza[] Efectos =
        {
            new Pieza { nombre = "Ninguno", nivel = 1 },
            new Pieza { nombre = "Brillo dorado", nivel = 1, icono = "gem_red_circle", color = Hex("#ffc05c") },
            new Pieza { nombre = "Estrellas", nivel = 3, icono = "gem_yellow_star" },
            new Pieza { nombre = "Aura violeta", nivel = 5, icono = "aura", color = Hex("#6946b8") },
            new Pieza { nombre = "Órbita turquesa", nivel = 4, icono = "gem_blue_triangle", color = Hex("#5ee8dc") },
            new Pieza { nombre = "Brasas", nivel = 2, icono = "gem_orange_crescent", color = Hex("#ffa14d") }
        };

        static readonly string[] Categorias = { "Pelo", "Túnicas", "Accesorios", "Efectos" };
        static readonly string[] Detalles = { "Estilos", "Colores", "Piezas", "Magia" };

        Font font;
        Texture2D baseMagnus;
        Texture2D capaTextura;
        Texture2D brilloTextura;
        readonly System.Collections.Generic.Dictionary<string, Texture2D> iconos = new();
        SkinnedMeshRenderer modelo;
        CosmeticosMagnus cosmeticos;
        RenderTexture renderMagnus;
        readonly Texture2D[,] aspectos = new Texture2D[5, 6];
        RawImage vista;
        RawImage capa;
        RawImage broche;
        RawImage aura;
        RectTransform figura;
        Vector2 figuraBase;
        RectTransform efectoRaiz;
        int pelo;
        int color;
        int accesorio;
        int efecto;
        int categoria;
        readonly RawImage[] marcosCategoria = new RawImage[4];
        readonly Image[] marcosOpcion = new Image[6];
        readonly RawImage[] muestrasOpcion = new RawImage[6];
        readonly Text[] textosOpcion = new Text[6];
        readonly Text[] candados = new Text[6];
        Text aviso;
        Text nivelTexto;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            baseMagnus = Recortar(Leer("Personaje/magnus.png"));
            capaTextura = CrearCapa();
            brilloTextura = CrearBrillo();
            iconos["capa"] = capaTextura;
            iconos["aura"] = brilloTextura;
            foreach (Pieza pieza in Accesorios)
                CargarIcono(pieza.icono);
            foreach (Pieza pieza in Efectos)
                CargarIcono(pieza.icono);
            modelo = GameObject.Find("EstudioMagnus")?.GetComponentInChildren<SkinnedMeshRenderer>(true);
            cosmeticos = CosmeticosMagnus.Para(modelo);
            renderMagnus = modelo != null ? Resources.Load<RenderTexture>("Personaje/Magnus_RT") : null;
            pelo = IndiceValido(Pelos, AjustesJuego.Pelo);
            color = IndiceValido(TunicaColores, AjustesJuego.ColorTunica);
            accesorio = IndiceValido(Accesorios, AjustesJuego.Accesorio);
            efecto = IndiceValido(Efectos, AjustesJuego.Efecto);
            Construir();
            PrepararMusica();
        }

        void Update()
        {
            if (figura != null)
                figura.anchoredPosition = figuraBase + new Vector2(0f, Mathf.Sin(Time.time * 1.6f) * 7f);

            AnimarEfecto();
            if (Input.GetKeyDown(KeyCode.Escape))
                Volver();
        }

        void Construir()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var lienzo = new GameObject("Lienzo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = lienzo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = lienzo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform raiz = lienzo.transform;

            string rutaFondo = File.Exists(Path.Combine(Application.streamingAssetsPath, "Menu", "personalizacion.png"))
                ? "Menu/personalizacion.png"
                : "Menu/fondo.png";
            var fondo = Imagen(raiz, "Fondo", Leer(rutaFondo), Vector2.zero, 1920f);
            Estirar(fondo.rectTransform);

            Texture2D pergamino = Leer("Menu/pergamino.png");
            Texture2D boton = Leer("Menu/boton.png");
            var titulo = Imagen(raiz, "Pergamino", pergamino, new Vector2(0f, 492f), 640f, 78f);
            var sub = Texto(titulo.transform, "Personaliza a Magnus", 30, Hex("#5a3b24"), FontStyle.Bold);
            sub.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            sub.rectTransform.sizeDelta = new Vector2(480f, 44f);

            ConstruirFigura(raiz);
            ConstruirCategorias(raiz, boton);
            ConstruirOpciones(raiz);
            ConstruirPie(raiz, boton);
            Refrescar();
        }

        void ConstruirFigura(Transform raiz)
        {
            var grupo = new GameObject("Figura", typeof(RectTransform));
            grupo.transform.SetParent(raiz, false);
            figura = grupo.GetComponent<RectTransform>();
            figura.anchorMin = figura.anchorMax = new Vector2(0.5f, 0.5f);
            figura.pivot = new Vector2(0.5f, 0.5f);
            figura.sizeDelta = new Vector2(560f, 700f); //Agranda a Magnus
            figura.anchoredPosition = new Vector2(0f, 160f); //baja la figuara de Magnus al piso en pocas palabras
            figuraBase = figura.anchoredPosition;

            aura = Imagen(grupo.transform, "Aura", brilloTextura, new Vector2(0f, 10f), 250f, 280f);
            aura.color = new Color(1f, 1f, 1f, 0.28f);
            aura.gameObject.SetActive(false);

            capa = Imagen(grupo.transform, "Capa", capaTextura, new Vector2(0f, -40f), 170f, 240f);

            vista = Imagen(grupo.transform, "Magnus", baseMagnus, Vector2.zero, 175f);// Recupara para el giro de 360 grados
            vista.raycastTarget = true; // Permite recibir el ratón sobre el personaje
            vista.gameObject.AddComponent<RotarMagnusUI>(); // Conecta el giro 360°
            EncajarAlto(vista, 330f);

            broche = Imagen(grupo.transform, "Accesorio", null, new Vector2(0f, 18f), 36f);

            var efectos = new GameObject("Efectos", typeof(RectTransform));
            efectos.transform.SetParent(grupo.transform, false);
            efectoRaiz = efectos.GetComponent<RectTransform>();
            efectoRaiz.anchorMin = efectoRaiz.anchorMax = new Vector2(0.5f, 0.5f);
            efectoRaiz.pivot = new Vector2(0.5f, 0.5f);
            efectoRaiz.anchoredPosition = Vector2.zero;
            efectoRaiz.sizeDelta = new Vector2(260f, 340f);
        }

        void ConstruirCategorias(Transform raiz, Texture2D madera)
        {
            for (int i = 0; i < Categorias.Length; i++)
                CrearCategoria(raiz, madera, Categorias[i], Detalles[i], new Vector2(-690f, 248f - i * 92f), i);
        }

        void CrearCategoria(Transform raiz, Texture2D madera, string titulo, string detalle, Vector2 posicion, int indice)
        {
            var placa = Imagen(raiz, titulo, madera, posicion, 300f, 76f);
            placa.raycastTarget = true;
            marcosCategoria[indice] = placa;
            var boton = placa.gameObject.AddComponent<Button>();
            boton.targetGraphic = placa;
            boton.navigation = new Navigation { mode = Navigation.Mode.None };
            int elegido = indice;
            boton.onClick.AddListener(() =>
            {
                categoria = elegido;
                if (aviso != null)
                    aviso.text = "";
                Refrescar();
            });

            var cabeza = Texto(placa.transform, titulo, 26, Hex("#fff6ea"), FontStyle.Bold);
            cabeza.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            cabeza.rectTransform.sizeDelta = new Vector2(240f, 32f);
            Contorno(cabeza, new Color(0.28f, 0.13f, 0.05f, 0.95f));
            var cuerpo = Texto(placa.transform, detalle, 15, Hex("#ffe08a"), FontStyle.Bold);
            cuerpo.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            cuerpo.rectTransform.sizeDelta = new Vector2(240f, 22f);
            Contorno(cuerpo, new Color(0.28f, 0.13f, 0.05f, 0.9f));
        }

        void ConstruirOpciones(Transform raiz)
        {
            Sprite panel = Resources.Load<Sprite>("FluxLab/panel_beige");
            for (int i = 0; i < 6; i++)
            {
                int columna = i % 3;
                int fila = i / 3;
                var marco = new GameObject("Opcion" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                marco.transform.SetParent(raiz, false);
                var rect = marco.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(148f, 132f);
                rect.anchoredPosition = new Vector2(500f + columna * 162f, 188f - fila * 150f);
                var imagen = marco.GetComponent<Image>();
                imagen.sprite = panel;
                imagen.type = Image.Type.Sliced;
                marcosOpcion[i] = imagen;
                int indice = i;
                var boton = marco.GetComponent<Button>();
                boton.targetGraphic = imagen;
                boton.navigation = new Navigation { mode = Navigation.Mode.None };
                boton.onClick.AddListener(() => ElegirOpcion(indice));
                marco.AddComponent<HoverScale>().scale = 1.035f;

                var muestra = Imagen(marco.transform, "Muestra", Texture2D.whiteTexture, new Vector2(0f, 18f), 46f, 46f);
                muestrasOpcion[i] = muestra;

                textosOpcion[i] = Texto(marco.transform, "", 16, Hex("#3b2a22"), FontStyle.Bold);
                textosOpcion[i].rectTransform.anchoredPosition = new Vector2(0f, -28f);
                textosOpcion[i].rectTransform.sizeDelta = new Vector2(132f, 48f);

                candados[i] = Texto(marco.transform, "", 15, Hex("#6a4030"), FontStyle.Bold);
                candados[i].rectTransform.anchoredPosition = new Vector2(0f, 51f);
                candados[i].rectTransform.sizeDelta = new Vector2(124f, 25f);
            }

            aviso = Texto(raiz, "", 20, Hex("#fff4e0"), FontStyle.Bold);
            aviso.rectTransform.anchoredPosition = new Vector2(657f, -72f);
            aviso.rectTransform.sizeDelta = new Vector2(460f, 56f);
        }

        void ConstruirPie(Transform raiz, Texture2D boton)
        {
            CrearPlaca(raiz, boton, "GUARDAR Y SALIR", new Vector2(-760f, -470f), 320f, 68f, Guardar);
            CrearPlaca(raiz, boton, "COMO ANTES", new Vector2(0f, -470f), 280f, 68f, Restablecer);
            CrearPlaca(raiz, boton, "VOLVER", new Vector2(760f, -470f), 220f, 68f, Volver);

            var puntos = Imagen(raiz, "Puntos", boton, new Vector2(760f, 455f), 280f, 78f);
            nivelTexto = Texto(puntos.transform, "", 22, Hex("#ffe08a"), FontStyle.Bold);
            Estirar(nivelTexto.rectTransform);
            Contorno(nivelTexto, new Color(0.25f, 0.12f, 0.05f, 0.9f));
        }

        void CrearPlaca(Transform raiz, Texture2D textura, string etiqueta, Vector2 posicion, float ancho, float alto, UnityEngine.Events.UnityAction accion)
        {
            var placa = Imagen(raiz, etiqueta, textura, posicion, ancho, alto);
            placa.raycastTarget = true;
            var ui = placa.gameObject.AddComponent<Button>();
            ui.targetGraphic = placa;
            ui.onClick.AddListener(accion);
            placa.gameObject.AddComponent<HoverScale>().scale = 1.04f;
            var texto = Texto(placa.transform, etiqueta, 22, Hex("#fff6ea"), FontStyle.Bold);
            Estirar(texto.rectTransform);
            Contorno(texto, new Color(0.25f, 0.12f, 0.05f, 0.9f));
        }

        /// <summary>
        /// Aplica la opción a la vista previa si cumple su requisito de nivel.
        /// </summary>
        void ElegirOpcion(int indice)
        {
            Pieza[] lista = ListaActual();
            if (indice < 0 || indice >= lista.Length)
                return;
            if (AjustesJuego.NivelAlcanzado < lista[indice].nivel)
            {
                aviso.text = "Se abre en el nivel " + lista[indice].nivel + ".\nCompleta la prueba de la mesa.";
                return;
            }

            aviso.text = "";
            if (categoria == 0)
                pelo = indice;
            else if (categoria == 1)
                color = indice;
            else if (categoria == 2)
                accesorio = indice;
            else
                efecto = indice;
            Refrescar();
        }

        void Restablecer()
        {
            var rotador = vista.GetComponent<RotarMagnusUI>();
            if (rotador != null) rotador.RestablecerRotacion();
            pelo = 0;
            color = 0;
            accesorio = 0;
            efecto = 0;
            categoria = 0;
            aviso.text = "Magnus quedó como al principio.\nPulsa Guardar y salir si quieres conservarlo.";
            Refrescar();
        }

        /// <summary>
        /// Actualiza el modelo y los indicadores de selección en las tarjetas del vestidor.
        /// </summary>
        void Refrescar()
        {
            AplicarAspecto();
            ActualizarColor3D();

            if (cosmeticos != null && renderMagnus != null)
            {
                cosmeticos.Aplicar(accesorio, efecto);
                capa.gameObject.SetActive(false);
                broche.gameObject.SetActive(false);
                aura.gameObject.SetActive(false);
            }
            else
            {
                MostrarAdornos2D();
            }

            for (int i = 0; i < marcosCategoria.Length; i++)
                marcosCategoria[i].color = i == categoria ? Color.white : new Color(0.62f, 0.54f, 0.44f, 1f);

            Pieza[] lista = ListaActual();
            int seleccionado = SeleccionActual();
            for (int i = 0; i < marcosOpcion.Length; i++)
            {
                bool visible = i < lista.Length;
                marcosOpcion[i].gameObject.SetActive(visible);
                if (!visible)
                    continue;
                bool abierto = AjustesJuego.NivelAlcanzado >= lista[i].nivel;
                bool activo = abierto && i == seleccionado;
                marcosOpcion[i].color = activo ? Hex("#ffdd8a") : abierto ? Hex("#f4ead7") : Hex("#b9a991");
                PintarMuestra(i, abierto);
                textosOpcion[i].text = lista[i].nombre;
                candados[i].text = activo ? "Equipado" : abierto ? "" : "Nivel " + lista[i].nivel;
            }

            if (nivelTexto != null)
                nivelTexto.text = "Puntos:  " + AjustesJuego.MejorPuntaje + "\nNivel:  " + AjustesJuego.NivelAlcanzado;
        }

        Pieza[] ListaActual()
        {
            if (categoria == 0)
                return Pelos;
            if (categoria == 1)
                return TunicaColores;
            if (categoria == 2)
                return Accesorios;
            return Efectos;
        }

        int SeleccionActual()
        {
            if (categoria == 0)
                return pelo;
            if (categoria == 1)
                return color;
            if (categoria == 2)
                return accesorio;
            return efecto;
        }

        void MostrarAdornos2D()
        {
            capa.gameObject.SetActive(accesorio == 2);
            capa.color = Hex("#51419c");
            broche.gameObject.SetActive(accesorio > 0 && accesorio != 2);
            if (broche.gameObject.activeSelf)
            {
                broche.texture = iconos[Accesorios[accesorio].icono];
                broche.rectTransform.anchoredPosition = accesorio == 1 ? new Vector2(-73f, -90f) : new Vector2(12f, -49f);
                EncajarAlto(broche, accesorio == 1 ? 65f : 44f);
            }

            aura.gameObject.SetActive(efecto == 1 || efecto == 3);
            aura.color = efecto == 3 ? Hex("#a685ff") : Hex("#ffc05c");
            for (int i = 0; i < efectoRaiz.childCount; i++)
                efectoRaiz.GetChild(i).gameObject.SetActive(false);
            if (efecto == 0 || efecto == 1 || efecto == 3)
                return;

            Texture2D icono = iconos[Efectos[efecto].icono];
            for (int i = 0; i < 6; i++)
            {
                var mote = i < efectoRaiz.childCount
                    ? efectoRaiz.GetChild(i).GetComponent<RawImage>()
                    : Imagen(efectoRaiz, "Partícula", icono, Vector2.zero, 28f);
                mote.texture = icono;
                mote.gameObject.SetActive(true);
            }
        }

        void AnimarEfecto()
        {
            if (aura.gameObject.activeSelf)
            {
                float pulso = 1f + Mathf.Sin(Time.time * 1.7f) * 0.07f;
                aura.rectTransform.localScale = new Vector3(pulso, pulso, 1f);
            }

            for (int i = 0; i < efectoRaiz.childCount; i++)
            {
                var rect = (RectTransform)efectoRaiz.GetChild(i);
                float angulo = Time.time * 1.4f + i * Mathf.PI / 3f;
                rect.anchoredPosition = new Vector2(Mathf.Cos(angulo) * 135f, Mathf.Sin(angulo) * 118f);
            }
        }

        // La interfaz muestra la textura que renderiza la cámara de Magnus, con una ilustración como respaldo.
        void AplicarAspecto()
        {
            vista.texture = renderMagnus != null ? renderMagnus : Aspecto(pelo, color);
            EncajarAlto(vista, renderMagnus != null ? 880f : 565f);
            vista.rectTransform.anchoredPosition = Vector2.zero;
            vista.color = Color.white;
        }

        void ActualizarColor3D()
        {
            if (modelo == null || modelo.sharedMaterial == null)
                return;

            var propiedades = new MaterialPropertyBlock();
            modelo.GetPropertyBlock(propiedades);
            propiedades.SetColor("_ColorTunica", color == 0 ? Color.white : TunicaColores[color].color);
            propiedades.SetColor("_ColorPelo", pelo == 0 ? Color.white : Pelos[pelo].color);
            modelo.SetPropertyBlock(propiedades);
        }

        void PintarMuestra(int indice, bool abierto)
        {
            RawImage muestra = muestrasOpcion[indice];
            Pieza pieza = ListaActual()[indice];
            muestra.gameObject.SetActive(categoria < 2 || pieza.icono != null);
            muestra.rectTransform.anchoredPosition = new Vector2(0f, 15f);
            if (categoria == 0)
            {
                muestra.texture = Aspecto(indice, 0);
                muestra.color = new Color(1f, 1f, 1f, abierto ? 1f : 0.5f);
                EncajarAlto(muestra, 70f);
                return;
            }

            if (categoria == 1)
            {
                muestra.texture = Texture2D.whiteTexture;
                muestra.color = pieza.color;
                muestra.rectTransform.sizeDelta = new Vector2(42f, 42f);
                return;
            }

            if (pieza.icono == null)
                return;

            muestra.texture = iconos[pieza.icono];
            Color tinte = pieza.color.a > 0f ? pieza.color : Color.white;
            if (pieza.icono == "capa")
                tinte = Hex("#51419c");
            tinte.a = abierto ? 1f : 0.5f;
            muestra.color = tinte;
            EncajarAlto(muestra, pieza.icono == "aura" ? 78f : 54f);
        }

        void CargarIcono(string nombre)
        {
            if (nombre != null && !iconos.ContainsKey(nombre))
                iconos.Add(nombre, TexturaDeSprite("FluxLab/" + nombre));
        }

        Texture2D Aspecto(int indicePelo, int indiceColor)
        {
            if (aspectos[indicePelo, indiceColor] == null)
            {
                bool teñirPelo = Pelos[indicePelo].color.a > 0.2f;
                bool teñirRopa = indiceColor > 0;
                aspectos[indicePelo, indiceColor] = !teñirPelo && !teñirRopa
                    ? baseMagnus
                    : Recolorear(baseMagnus, Pelos[indicePelo].color, teñirPelo, TunicaColores[indiceColor].color, teñirRopa);
            }

            return aspectos[indicePelo, indiceColor];
        }

        Texture2D Recolorear(Texture2D origen, Color peloColor, bool teñirPelo, Color tunicaColor, bool teñirRopa)
        {
            Color[] pixeles = origen.GetPixels();
            int ancho = origen.width;
            int alto = origen.height;
            int total = pixeles.Length;
            var tela = new float[total];
            var cabello = new float[total];
            var libre = new bool[total];

            for (int i = 0; i < total; i++)
            {
                Color pixel = pixeles[i];
                if (pixel.a < 0.12f)
                    continue;
                float luma = pixel.r * 0.3f + pixel.g * 0.59f + pixel.b * 0.11f;
                float max = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
                float min = Mathf.Min(pixel.r, Mathf.Min(pixel.g, pixel.b));
                float sat = max <= 0.001f ? 0f : (max - min) / max;
                float desdeAbajo = ((i / ancho) + 0.5f) / alto;
                bool piel = pixel.r > 0.62f && pixel.g > 0.45f && pixel.r > pixel.b + 0.04f;
                bool gafas = pixel.b > pixel.r + 0.05f && pixel.g > 0.25f;
                bool zapatos = desdeAbajo < 0.11f && pixel.r > pixel.g + 0.03f && pixel.r > pixel.b;
                if (piel || gafas || zapatos || luma < 0.08f || sat > 0.34f)
                    continue;

                libre[i] = true;
                if (teñirPelo && desdeAbajo > 0.68f)
                    cabello[i] = 1f;
                else if (teñirRopa && desdeAbajo > 0.10f && desdeAbajo <= 0.68f)
                    tela[i] = 1f;
            }

            for (int paso = 0; paso < 2; paso++)
            {
                float[] telaSuave = (float[])tela.Clone();
                float[] peloSuave = (float[])cabello.Clone();
                for (int y = 1; y < alto - 1; y++)
                {
                    for (int x = 1; x < ancho - 1; x++)
                    {
                        int i = y * ancho + x;
                        if (!libre[i])
                            continue;
                        float sumaTela = 0f;
                        float sumaPelo = 0f;
                        int cuenta = 0;
                        for (int oy = -1; oy <= 1; oy++)
                        {
                            for (int ox = -1; ox <= 1; ox++)
                            {
                                int j = (y + oy) * ancho + (x + ox);
                                if (!libre[j])
                                    continue;
                                sumaTela += tela[j];
                                sumaPelo += cabello[j];
                                cuenta++;
                            }
                        }

                        if (cuenta == 0)
                            continue;
                        telaSuave[i] = sumaTela / cuenta;
                        peloSuave[i] = sumaPelo / cuenta;
                    }
                }

                tela = telaSuave;
                cabello = peloSuave;
            }

            for (int i = 0; i < total; i++)
            {
                float peso = Mathf.Max(tela[i], cabello[i]);
                if (peso < 0.12f)
                    continue;
                Color pixel = pixeles[i];
                float luma = pixel.r * 0.3f + pixel.g * 0.59f + pixel.b * 0.11f;
                bool esPelo = cabello[i] >= tela[i];
                Color tinte = esPelo ? peloColor : tunicaColor;
                float brillo = Mathf.Clamp(luma / (esPelo ? 0.22f : 0.24f), 0.32f, 1.08f);
                Color destino = Color.Lerp(pixel, tinte * brillo, peso * (esPelo ? 0.82f : 0.92f));
                destino.a = pixel.a;
                pixeles[i] = destino;
            }

            var copia = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            copia.SetPixels(pixeles);
            copia.Apply();
            copia.filterMode = FilterMode.Bilinear;
            return copia;
        }

        /// <summary>
        /// Persiste la apariencia elegida y regresa al menú principal.
        /// </summary>
        void Guardar()
        {
            AjustesJuego.Pelo = pelo;
            AjustesJuego.ColorTunica = color;
            AjustesJuego.Accesorio = accesorio;
            AjustesJuego.Efecto = efecto;
            AjustesJuego.GuardarApariencia();
            SceneManager.LoadScene("MenuPrincipal");
        }

        void Volver()
        {
            SceneManager.LoadScene("MenuPrincipal");
        }

        void PrepararMusica()
        {
            var clip = Resources.Load<AudioClip>("FluxLab/Audio/menu");
            if (clip == null)
                return;
            var fuente = gameObject.AddComponent<AudioSource>();
            fuente.clip = clip;
            fuente.loop = true;
            fuente.playOnAwake = false;
            fuente.volume = 0.42f * AjustesJuego.NivelMusica;
            fuente.Play();
        }

        void SoltarBurbujas(Transform raiz)
        {
            Texture2D[] burbujas = new Texture2D[3];
            string[] nombres = { "burbuja_a", "burbuja_b", "burbuja_c" };
            for (int i = 0; i < nombres.Length; i++)
                burbujas[i] = TexturaDeSprite("FluxLab/" + nombres[i]);
            for (int i = 0; i < 8; i++)
            {
                if (burbujas[i % 3] == null)
                    continue;
                var imagen = Imagen(raiz, "BurbujaFondo" + i, burbujas[i % 3], new Vector2(-820f + i * 230f, -400f + (i * 140) % 800), 24f + (i % 4) * 12f);
                imagen.color = new Color(1f, 1f, 1f, 0.8f);
                var flotante = imagen.gameObject.AddComponent<BurbujaFlotante>();
                flotante.velocidad = 16f + (i % 3) * 10f;
                flotante.amplitud = 12f;
            }
        }

        static int IndiceValido(Pieza[] lista, int indice)
        {
            indice = Mathf.Clamp(indice, 0, lista.Length - 1);
            if (AjustesJuego.NivelAlcanzado < lista[indice].nivel)
                return 0;
            return indice;
        }

        static Texture2D TexturaDeSprite(string ruta)
        {
            Sprite sprite = Resources.Load<Sprite>(ruta);
            if (sprite != null)
                return sprite.texture;
            return Resources.Load<Texture2D>(ruta);
        }

        static Texture2D CrearCapa()
        {
            const int ancho = 80;
            const int alto = 120;
            var textura = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            var pixeles = new Color[ancho * alto];
            for (int y = 0; y < alto; y++)
            {
                for (int x = 0; x < ancho; x++)
                {
                    float nx = (x - ancho * 0.5f) / (ancho * 0.46f);
                    float ny = (y - alto * 0.42f) / (alto * 0.55f);
                    float dentro = nx * nx + ny * ny;
                    pixeles[y * ancho + x] = new Color(1f, 1f, 1f, dentro < 1f ? 0.92f : 0f);
                }
            }

            textura.SetPixels(pixeles);
            textura.Apply();
            textura.filterMode = FilterMode.Bilinear;
            return textura;
        }

        static Texture2D CrearBrillo()
        {
            const int n = 128;
            var textura = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var pixeles = new Color[n * n];
            float centro = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - centro) / centro;
                    float dy = (y - centro) / (centro * 1.15f);
                    float distancia = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - distancia);
                    alpha *= alpha;
                    pixeles[y * n + x] = new Color(1f, 1f, 1f, alpha * 0.85f);
                }
            }

            textura.SetPixels(pixeles);
            textura.Apply();
            textura.filterMode = FilterMode.Bilinear;
            return textura;
        }

        static Texture2D RecortarBase(Texture2D origen, float quitarAbajo)
        {
            Texture2D recortada = Recortar(origen);
            int quitar = Mathf.RoundToInt(recortada.height * Mathf.Clamp01(quitarAbajo));
            if (quitar < 2 || quitar >= recortada.height - 4)
                return recortada;
            int nuevoAlto = recortada.height - quitar;
            var copia = new Texture2D(recortada.width, nuevoAlto, TextureFormat.RGBA32, false);
            copia.SetPixels(recortada.GetPixels(0, quitar, recortada.width, nuevoAlto));
            copia.Apply();
            copia.filterMode = FilterMode.Bilinear;
            return copia;
        }

        static Texture2D Recortar(Texture2D origen)
        {
            if (origen == null)
                return Texture2D.whiteTexture;
            Color[] pixeles = origen.GetPixels();
            int ancho = origen.width;
            int alto = origen.height;
            int minX = ancho;
            int minY = alto;
            int maxX = 0;
            int maxY = 0;
            bool hay = false;
            for (int y = 0; y < alto; y++)
            {
                for (int x = 0; x < ancho; x++)
                {
                    if (pixeles[y * ancho + x].a <= 0.08f)
                        continue;
                    hay = true;
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }

            if (!hay)
                return origen;
            int recorteAncho = maxX - minX + 1;
            int recorteAlto = maxY - minY + 1;
            var copia = new Texture2D(recorteAncho, recorteAlto, TextureFormat.RGBA32, false);
            copia.SetPixels(origen.GetPixels(minX, minY, recorteAncho, recorteAlto));
            copia.Apply();
            copia.filterMode = FilterMode.Bilinear;
            return copia;
        }

        static Texture2D Leer(string relativo)
        {
            string ruta = Path.Combine(Application.streamingAssetsPath, relativo);
            if (!File.Exists(ruta))
                return Texture2D.whiteTexture;
            var textura = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            textura.LoadImage(File.ReadAllBytes(ruta));
            textura.filterMode = FilterMode.Bilinear;
            return textura;
        }

        RawImage Imagen(Transform padre, string nombre, Texture2D textura, Vector2 posicion, float ancho, float alto = -1f)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(padre, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = posicion;
            float relacion = textura == null || textura.height <= 0 ? 1f : textura.width / (float)Mathf.Max(1, textura.height);
            if (alto < 0f)
                alto = ancho / relacion;
            rect.sizeDelta = new Vector2(ancho, alto);
            var imagen = go.GetComponent<RawImage>();
            imagen.texture = textura;
            imagen.raycastTarget = false;
            return imagen;
        }

        static void EncajarAlto(RawImage imagen, float alto)
        {
            Texture textura = imagen.texture;
            float relacion = textura == null || textura.height <= 0 ? 1f : textura.width / (float)textura.height;
            imagen.rectTransform.sizeDelta = new Vector2(alto * relacion, alto);
        }

        Text Texto(Transform padre, string contenido, int tamano, Color colorTexto, FontStyle estilo)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(padre, false);
            var texto = go.GetComponent<Text>();
            texto.font = font;
            texto.text = contenido;
            texto.fontSize = tamano;
            texto.fontStyle = estilo;
            texto.color = colorTexto;
            texto.alignment = TextAnchor.MiddleCenter;
            texto.horizontalOverflow = HorizontalWrapMode.Wrap;
            texto.verticalOverflow = VerticalWrapMode.Overflow;
            texto.raycastTarget = false;
            texto.rectTransform.sizeDelta = new Vector2(240f, 40f);
            return texto;
        }

        static void Contorno(Text texto, Color color)
        {
            var contorno = texto.gameObject.AddComponent<Outline>();
            contorno.effectColor = color;
            contorno.effectDistance = new Vector2(1.3f, -1.3f);
        }

        static void Estirar(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static Color Hex(string valor)
        {
            ColorUtility.TryParseHtmlString(valor, out Color color);
            return color;
        }
    }
}
