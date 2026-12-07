using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Poder = FluxLab.LogrosJuego.Poder;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FluxLab
{
    /// <summary>
    /// El nivel 3 (Jardín de Luna) completo, con su propio código: bienvenida, 3 rondas distintas,
    /// caldero que reacciona, pausa, Mishi y resultados. La mesa de Brenda solo lo activa cuando el nivel es el 3.
    /// </summary>
    public class Nivel3Juego : MonoBehaviour
    {
        public const int Nivel = 3;

        // ---------------- Medidas del escenario (fondo_nivel3.png, lienzo de 1920x1080) ----------------
        const float SueloMesa = -255f;      // donde pisan Magnus, el caldero y los frascos de la mesa
        const float AlturaRotura = -330f;   // dónde se rompe un frasco que cae de la mesa
        const float MesaIzquierda = -690f;
        const float MesaDerecha = 730f;

        // Mishi solo salta a lo largo de la mesa (mismo y → arcos horizontales, nunca flota)
        static readonly MishiAnimado.Plataforma[] PlataformasMishi =
        {
            new MishiAnimado.Plataforma(-580f, -260f, -255f),  // 0: izquierda de la mesa
            new MishiAnimado.Plataforma(-200f,  150f, -255f),  // 1: centro de la mesa
            new MishiAnimado.Plataforma( 220f,  620f, -255f),  // 2: derecha de la mesa
        };

        // ---------------- Ingredientes ----------------
        struct Ing
        {
            public string sprite;
            public string nombre;
            public Color color;
        }

        static readonly IngredientKind[] Orden =
        {
            IngredientKind.Fuego, IngredientKind.Gota, IngredientKind.Polvo,
            IngredientKind.Hierba, IngredientKind.Cristal, IngredientKind.Lagrima
        };

        readonly Dictionary<IngredientKind, Ing> catalogo = new Dictionary<IngredientKind, Ing>();

        enum Resultado
        {
            Pendiente,
            Acierto,
            Fallo
        }

        // ---------------- Escena ----------------
        Transform raiz;
        RectTransform mundo;
        Nivel3Caldero caldero;
        Nivel3Magnus magnus;
        Nivel3Pergamino pergamino;
        MishiAnimado mishi;
        GrilloAnimado grillo;
        MariposaAnimada mariposa;
        readonly List<Nivel3Lampara> lamparas = new List<Nivel3Lampara>();
        RectTransform capa;           // lo que se mueve por encima del pergamino (Mishi, grillo, frascos)
        AudioSource musica;
        AudioSource burbujasSonido;
        GameObject rayaAudio;
        Image[] fondosHuecos;
        Image[] gemasHuecos;
        Text textoRonda;
        Text textoPuntos;
        Text textoToast;
        Image fogonazo;
        GameObject panelBienvenida;
        GameObject panelPausa;
        GameObject panelConfirmar;
        bool confirmando;
        GameObject botonPausa;
        AudioSource sfx;
        Coroutine toastCo;

        // ---------------- Partida ----------------
        int rondas;
        int largo;
        float segundos;
        readonly List<IngredientKind> receta = new List<IngredientKind>();
        int colocados;
        bool entradaAbierta;
        Resultado resultado;
        int puntos;
        int fallosTotales;
        int rondaActual;
        bool empezar;
        bool pausado;
        bool partidaEnCurso;
        bool memorizando;
        bool tiempoLento;
        bool mirandoOtraVez;
        bool escudoArmado;
        BarraPoderes poderes;
        float PasoMemoria => Time.deltaTime * (tiempoLento ? 0.55f : 1f);

        // ---------------- Estadísticas de desempeño ----------------
        int rondasGanadas;
        int rachaConsActual;
        int rachaConsMax;
        float tiempoTotalRondas;

        // ---------------- Vidas ----------------
        const int TotalVidas = 3;

        // ---------------- Chispas de ingredientes ----------------
        Vector2[] posicionesGema;
        const float DuracionRoturaVida = 0.6f;
        int vidasRestantes;
        Image[] imagenesVida;
        float[] relojRoturaVida;
        Vector2[] posicionVida;

        // =====================================================================================
        // Construcción
        // =====================================================================================

        void Awake()
        {
            Taller taller = NivelesTaller.De(Nivel);
            rondas = taller.rondas;
            largo = Mathf.Clamp(taller.receta, 1, 5);
            segundos = taller.segundos;

            LlenarCatalogo();
            Construir();
        }

        void Start()
        {
            StartCoroutine(Partida());
            StartCoroutine(Travesuras());
            StartCoroutine(ChispasFlores());
            StartCoroutine(ChispasIngredientes());
            StartCoroutine(EstrellasHugaces());
            StartCoroutine(Luciernagas());
        }

        // Destellos decorativos que emergen de las flores y plantas del fondo.
        IEnumerator ChispasFlores()
        {
            // Zonas aproximadas de flores/plantas en el fondo_nivel3.png (lienzo 1920x1080, centro en 0,0).
            var zonas = new Vector2[]
            {
                new Vector2(-820f, -310f),  // flores abajo izquierda
                new Vector2(-750f, -260f),
                new Vector2(-760f,  310f),  // plantas colgantes arriba izquierda
                new Vector2(-690f,  360f),
                new Vector2( 720f,  260f),  // plantas colgantes arriba derecha
                new Vector2( 790f,  200f),
            };
            var colores = new Color[]
            {
                new Color(0.55f, 1f,   0.45f, 0.75f),  // verde mágico
                new Color(0.45f, 0.8f, 1f,   0.75f),  // azul lunar
                new Color(1f,    0.9f, 0.4f,  0.75f),  // dorado cálido
                new Color(0.9f,  0.5f, 1f,   0.75f),  // violeta
            };

            while (true)
            {
                Vector2 zona = zonas[Random.Range(0, zonas.Length)];
                Vector2 pos  = zona + new Vector2(Random.Range(-35f, 35f), Random.Range(-25f, 25f));
                Color c      = colores[Random.Range(0, colores.Length)];
                float lado   = Random.Range(12f, 26f);
                Particula.Crear(mundo, FrascoBrillante.Estrella(), pos, Vector2.one * lado, c,
                    new Vector2(Random.Range(-10f, 10f), Random.Range(18f, 42f)),
                    0f, Random.Range(1.4f, 2.2f), Random.Range(-50f, 50f), 0.5f);

                yield return new WaitForSeconds(Random.Range(0.25f, 0.6f));
            }
        }

        // Chispas que suben desde la gema de cada carta de ingrediente.
        IEnumerator ChispasIngredientes()
        {
            // Espera a que ConstruirBandeja haya registrado las posiciones.
            yield return new WaitUntil(() => posicionesGema != null);
            while (true)
            {
                int i = Random.Range(0, posicionesGema.Length);
                Color c = catalogo[Orden[i]].color;
                float lado = Random.Range(10f, 19f);
                Vector2 pos = posicionesGema[i] + new Vector2(Random.Range(-22f, 22f), Random.Range(-6f, 14f));
                Particula.Crear(raiz, FrascoBrillante.Estrella(), pos, Vector2.one * lado,
                    new Color(Mathf.Min(1f, c.r * 1.15f), Mathf.Min(1f, c.g * 1.15f), Mathf.Min(1f, c.b * 1.15f), 0.92f),
                    new Vector2(Random.Range(-14f, 14f), Random.Range(42f, 72f)),
                    0f, Random.Range(1.0f, 1.8f), Random.Range(-55f, 55f), 0.2f);
                yield return new WaitForSeconds(Random.Range(0.28f, 0.62f));
            }
        }

        // Estrellas fugaces que cruzan el cielo de vez en cuando (zona superior del fondo)
        IEnumerator EstrellasHugaces()
        {
            var spr = Nivel3UI.LuzSuave();
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(4f, 10f));

                bool izqAder = Random.value < 0.5f;
                float y     = Random.Range(200f, 460f);
                float startX = izqAder ? -980f :  980f;
                float dirX   = izqAder ?  1f   : -1f;
                float speed  = Random.Range(1800f, 2800f);
                float angulo = Random.Range(-20f, -5f) * dirX;
                Vector2 vel  = new Vector2(dirX * speed, Mathf.Tan(angulo * Mathf.Deg2Rad) * speed);

                // Cabeza brillante (punto más luminoso)
                Particula.Crear(mundo, spr,
                    new Vector2(startX, y), Vector2.one * 55f,
                    new Color(1f, 1f, 1f, 1f),
                    vel, 0f, Random.Range(0.35f, 0.6f), 0f, 0f);

                // Estela: 7-10 fragmentos que se van apagando
                int seg = Random.Range(7, 11);
                for (int k = 0; k < seg; k++)
                {
                    float ofs   = (k + 1) * -28f * dirX;
                    float alpha = Mathf.Lerp(0.85f, 0.08f, (float)k / (seg - 1));
                    float lado  = Mathf.Lerp(42f, 10f, (float)k / (seg - 1));
                    Particula.Crear(mundo, spr,
                        new Vector2(startX + ofs, y + Random.Range(-3f, 3f)),
                        Vector2.one * lado,
                        new Color(0.88f, 0.94f, 1f, alpha),
                        vel * Mathf.Lerp(0.9f, 0.5f, (float)k / (seg - 1)),
                        0f, Random.Range(0.3f, 0.55f), 0f, 0f);
                }
            }
        }

        // Luciérnagas mágicas — destellos con brillo real esparcidos por toda la escena
        IEnumerator Luciernagas()
        {
            var glow = Nivel3UI.LuzSuave();
            var est  = FrascoBrillante.Estrella();
            while (true)
            {
                Color c = Color.HSVToRGB(Random.Range(0f, 1f), 0.9f, 1f); c.a = 1f;
                float lado = Random.Range(16f, 30f);
                Vector2 pos = new Vector2(Random.Range(-850f, 850f), Random.Range(-320f, 500f));
                Vector2 vel = new Vector2(Random.Range(-55f, 55f), Random.Range(-20f, 65f));
                // Halo visible (luz real)
                Particula.Crear(mundo, glow, pos, Vector2.one * (lado * 2.8f), new Color(c.r, c.g, c.b, 0.5f),
                    vel, 0f, Random.Range(2.5f, 5.5f), Random.Range(-12f, 12f), 0.05f);
                // Núcleo brillante
                Particula.Crear(mundo, est, pos, Vector2.one * lado, c,
                    vel, 0f, Random.Range(2.5f, 5.5f), Random.Range(-15f, 15f), 0.08f);
                yield return new WaitForSeconds(Random.Range(0.08f, 0.22f));
            }
        }


        // ---- Los turnos de Mishi, el grillo y la mariposa ----
        // Casi todo el tiempo están descansando (en silencio). Cada tanto, uno de los tres hace su gracia
        // unos segundos y vuelve a descansar. Para cambiar el ritmo, se ajustan estos números.
        const float TurnoMinimo = 8f;       // segundos que dura la gracia de uno
        const float TurnoMaximo = 12f;
        const float CalmaMinima = 12f;      // segundos de calma entre una gracia y la siguiente
        const float CalmaMaxima = 20f;

        IEnumerator Travesuras()
        {
            Despertar(0, false);
            Despertar(1, false);
            Despertar(2, false);
            yield return new WaitForSeconds(Random.Range(6f, 10f));

            int anterior = -1;
            while (true)
            {
                // Solo mientras se juega: no en la bienvenida, ni memorizando (ahí mandan las distracciones de las rondas), ni en pausa
                yield return new WaitUntil(() => partidaEnCurso && !memorizando && !pausado);

                int quien;
                do { quien = Random.Range(0, 3); } while (quien == anterior);
                anterior = quien;

                Despertar(quien, true);
                float fin = Time.time + Random.Range(TurnoMinimo, TurnoMaximo);
                while (Time.time < fin && !memorizando)
                    yield return null;
                Despertar(quien, false);

                yield return new WaitForSeconds(Random.Range(CalmaMinima, CalmaMaxima));
            }
        }

        /// <summary>0 = Mishi, 1 = el grillo, 2 = la mariposa. activo = true les da su turno; false los manda a descansar.</summary>
        void Despertar(int quien, bool activo)
        {
            if (quien == 0 && mishi != null)
                mishi.Tranquila = !activo;
            else if (quien == 1 && grillo != null)
                grillo.tranquilo = !activo;
            else if (quien == 2 && mariposa != null)
                mariposa.Tranquila = !activo;
        }

        void LlenarCatalogo()
        {
            catalogo[IngredientKind.Fuego]   = new Ing { sprite = "Nivel3/ingredientes/fuego",    nombre = "Esencia", color = Nivel3UI.Hex("#e23b3b") };
            catalogo[IngredientKind.Gota]    = new Ing { sprite = "Nivel3/ingredientes/agua",     nombre = "Gota",    color = Nivel3UI.Hex("#3a78d8") };
            catalogo[IngredientKind.Polvo]   = new Ing { sprite = "Nivel3/ingredientes/estrella", nombre = "Polvo",   color = Nivel3UI.Hex("#f0c43a") };
            catalogo[IngredientKind.Hierba]  = new Ing { sprite = "Nivel3/ingredientes/cuadrado", nombre = "Hierba",  color = Nivel3UI.Hex("#3ea86a") };
            catalogo[IngredientKind.Cristal] = new Ing { sprite = "Nivel3/ingredientes/pentagono",nombre = "Cristal", color = Nivel3UI.Hex("#8a4ec4") };
            catalogo[IngredientKind.Lagrima] = new Ing { sprite = "Nivel3/ingredientes/luna",     nombre = "Lágrima", color = Nivel3UI.Hex("#f08a2a") };
        }

        void Construir()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var lienzo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = lienzo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var escalador = lienzo.GetComponent<CanvasScaler>();
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = new Vector2(1920f, 1080f);
            escalador.matchWidthOrHeight = 0.5f;
            raiz = lienzo.transform;

            ConstruirFondo();

            // Todo lo del escenario va dentro de "Mundo", que se sacude cuando explota el caldero.
            mundo = Nivel3UI.Vacio(raiz, "Mundo", Vector2.zero, Vector2.zero);
            Nivel3UI.Estirar(mundo);

            ConstruirLamparas();
            magnus = Nivel3Magnus.Crear(mundo, -520f, SueloMesa);
            caldero = Nivel3Caldero.Crear(mundo, 0f, SueloMesa, 430f);
            ConstruirHuecosDelCaldero();

            pergamino = Nivel3Pergamino.Crear(raiz);

            // Esta capa va por encima del pergamino: así, cuando Mishi o el grillo cruzan, se les ve de verdad.
            capa = Nivel3UI.Vacio(raiz, "CapaDistracciones", Vector2.zero, Vector2.zero);
            Nivel3UI.Estirar(capa);
            PonerFrascosYMishi();

            // La mariposa vuela por el escenario (por encima del pergamino, para poder posarse en él) y se posa en estos sitios
            mariposa = MariposaAnimada.Crear(capa, new[]
            {
                new Vector2(caldero.Boca.x + 110f, caldero.Boca.y + 22f),  // borde del caldero
                new Vector2( 590f,  116f),   // repisa derecha
                new Vector2(-380f,  164f),   // repisa izquierda
                new Vector2( 220f, SueloMesa), // mesa centro
                new Vector2(-450f, SueloMesa), // mesa izquierda
                new Vector2( 600f,  280f),   // zona alta derecha
                new Vector2(-500f,  320f),   // zona alta izquierda
            });

            ConstruirFlores();
            ConstruirBandeja();
            ConstruirMarcadores();
            ConstruirVidas();
            ConstruirMensajes();
            poderes = new BarraPoderes(this, raiz, new Vector2(64f, -63f), 0.78f,
                UsarPoder, new Vector2(0f, 114f), anclarIzquierda: true);
            ConstruirPausa();
            ConstruirConfirmacion();
            ConstruirAudio();
            ConstruirBienvenida();
            ConstruirBotonAudio();
        }

        void ConstruirFondo()
        {
            // Primero el fondo del nivel; si falta, el de siempre sin gato.
            Texture2D textura = Nivel3UI.LeerTextura("Menu/fondo_nivel3.png");
            if (textura == null)
                textura = Nivel3UI.LeerTextura("Menu/fondo_sin_gato.png");

            var go = new GameObject("Fondo", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(raiz, false);
            var imagen = go.GetComponent<RawImage>();
            imagen.texture = textura;
            imagen.raycastTarget = false;
            Nivel3UI.Estirar(imagen.rectTransform);
        }

        void ConstruirLamparas()
        {
            // Las lámparas colgantes animadas se quitaron (la pantalla estaba muy cargada). Para volver a ponerlas:
            //   lamparas.Add(Nivel3Lampara.Crear(mundo, new Vector2(-242f, 446f), 1.05f));   // la de arriba
            //   lamparas.Add(Nivel3Lampara.Crear(mundo, new Vector2(757f, 204f), 1.05f));    // la de la derecha
            // Solo queda la luz suave que titila sobre la lámpara del suelo, que ya está pintada en el fondo.
            lamparas.Add(Nivel3Lampara.CrearSoloLuz(mundo, new Vector2(-630f, -139f), 190f));
        }

        /// <summary>Cada ronda tiene su color de luz: 0 dorada, 1 azul lunar, 2 violeta mágica.</summary>
        void CambiarColorLamparas(int modo)
        {
            foreach (var lampara in lamparas)
                lampara.CambiarColor(modo);
        }

        void ReaccionarLamparas(Color color, float fuerza)
        {
            foreach (var lampara in lamparas)
                lampara.Reaccionar(color, fuerza);
        }

        void ConstruirHuecosDelCaldero()
        {
            // Una fila de huecos sobre el caldero: cada ingrediente correcto se queda ahí.
            fondosHuecos = new Image[largo];
            gemasHuecos = new Image[largo];
            float y = caldero.Boca.y + 150f;
            float centro = (largo - 1) * 0.5f;
            for (int i = 0; i < largo; i++)
            {
                var x = (i - centro) * 108f;
                fondosHuecos[i] = Nivel3UI.Imagen(mundo, "HuecoCaldero" + i, FrascoQuebradizo.Disco(), new Vector2(x, y), new Vector2(92f, 92f));
                fondosHuecos[i].color = new Color(0.1f, 0.06f, 0.2f, 0.45f);
                gemasHuecos[i] = Nivel3UI.Imagen(fondosHuecos[i].transform, "Gema", Nivel3UI.Solido(), Vector2.zero, new Vector2(70f, 70f), true);
                gemasHuecos[i].enabled = false;
            }
        }

        void PonerFrascosYMishi()
        {
            mishi = MishiAnimado.Crear(capa, PlataformasMishi);

            // El grillo vive encima del caldero y en la repisa de las pociones — nunca en el suelo
            float bocaY = caldero.Boca.y;
            var plataformasGrillo = new[]
            {
                new MishiAnimado.Plataforma(-120f,  120f, bocaY + 20f),  // 0: borde del caldero
                new MishiAnimado.Plataforma(-120f,  120f, bocaY + 75f),  // 1: justo encima del caldero
                new MishiAnimado.Plataforma( 420f,  600f, 116f),         // 2: repisa derecha (pociones)
                new MishiAnimado.Plataforma( 620f,  800f, 116f),         // 3: más pociones a la derecha
            };
            grillo = GrilloAnimado.Crear(capa, plataformasGrillo, mishi);
        }

        // ---- La bandeja de ingredientes ----
        // Con arte (bandeja.png) las 6 cartas ya vienen dibujadas dentro de la bandeja: se ponen encima botones
        // invisibles con la gema y el nombre. Estas medidas son de esa imagen (2172 x 724 píxeles).
        const float BandejaAncho = 2172f;
        const float BandejaAlto = 724f;
        const float CartaAncho = 300f;
        const float CartaAlto = 430f;
        const float CartaCentroY = 355f;       // desde el borde de arriba de la imagen
        static readonly float[] CartaCentroX = { 197f, 552f, 907f, 1262f, 1617f, 1972f };

        // Sin arte: cartas lisas, cada una del color pastel de su ingrediente
        static readonly string[] PastelCarta = { "#f4a79c", "#9cc3f2", "#f6dc8c", "#a4e0a8", "#c8a6ee", "#f6c08a" };

        void ConstruirFlores() { }

        void ConstruirBandeja()
        {
            Sprite arteBandeja = Nivel3UI.SpriteUI("bandeja");
            float yBandeja = arteBandeja != null ? -380f : -470f;

            if (arteBandeja != null)
                ConstruirBandejaConCartas(arteBandeja, new Vector2(50f, yBandeja));
            else
                ConstruirBandejaLisa();

            // Vaciar: botón ancho con una poción a la izquierda
            var vaciar = Nivel3UI.BotonConArte(raiz, "boton_ancho", "Vaciar", new Vector2(arteBandeja != null ? 790f : 745f, yBandeja),
                new Vector2(arteBandeja != null ? 252f : 270f, arteBandeja != null ? 95f : 105f), Vaciar, 34);
            vaciar.transform.GetChild(0).GetComponent<RectTransform>().anchoredPosition = new Vector2(26f, 0f);
            Nivel3UI.Icono(vaciar.transform, "pocion.png", new Vector2(-66f, 0f), 48f);
        }

        void ConstruirBandejaConCartas(Sprite arte, Vector2 centro)
        {
            const float ancho = 1300f;
            float k = ancho / BandejaAncho;
            Nivel3UI.Imagen(raiz, "Bandeja", arte, centro, new Vector2(ancho, BandejaAlto * k));

            posicionesGema = new Vector2[Orden.Length];

            for (int i = 0; i < Orden.Length; i++)
            {
                IngredientKind tipo = Orden[i];
                Ing info = catalogo[tipo];

                // Centro de esta carta dentro de la bandeja
                float cx = (CartaCentroX[i] - BandejaAncho * 0.5f) * k;
                float cy = (BandejaAlto * 0.5f - CartaCentroY) * k;
                Vector2 posicion = centro + new Vector2(cx, cy);
                posicionesGema[i] = posicion + new Vector2(0f, 16f); // posición de la gema en raiz

                // Un botón casi invisible del tamaño de la carta
                var carta = Nivel3UI.Imagen(raiz, "Carta_" + tipo, Nivel3UI.Solido(), posicion, new Vector2(CartaAncho * k, CartaAlto * k));
                carta.color = new Color(1f, 1f, 1f, 0.01f);
                carta.raycastTarget = true;
                var boton = carta.gameObject.AddComponent<Button>();
                boton.targetGraphic = carta;
                boton.transition = Selectable.Transition.None;
                boton.navigation = new Navigation { mode = Navigation.Mode.None };
                IngredientKind elegido = tipo;
                boton.onClick.AddListener(() => Elegir(elegido));
                carta.gameObject.AddComponent<HoverScale>().scale = 1.06f;

                // La gema en la parte de arriba, el nombre sobre el listón y el número en la esquina
                // La carta es lisa y de un solo color: la gema arriba y el nombre debajo, con letra clara y sombra suave
                Nivel3UI.Imagen(carta.transform, "Gema", Nivel3UI.Spr(info.sprite), new Vector2(0f, 18f), Vector2.one * 150f, true);
                var nombre = Nivel3UI.Texto(carta.transform, info.nombre, 25, Nivel3UI.Hex("#fff3da"), new Vector2(0f, -36f), new Vector2(170f, 34f));
                Nivel3UI.Contorno(nombre, new Color(0.1f, 0.05f, 0.03f, 0.75f), 1.6f);
                var numero = Nivel3UI.Texto(carta.transform, (i + 1).ToString(), 22, Nivel3UI.Hex("#fff3da"), new Vector2(-70f, 44f), new Vector2(34f, 28f));
                Nivel3UI.Contorno(numero, new Color(0.1f, 0.05f, 0.03f, 0.75f), 1.4f);

                // Halo colorido pulsante + chispas mágicas en el color de cada ingrediente
                BrilloCarta.Crear(carta.transform, CartaAncho * k, CartaAlto * k, info.color);
                FrascoBrillante.Crear(carta.transform, 62f, 92f, info.color);
            }
        }

        void ConstruirBandejaLisa()
        {
            var bandeja = Nivel3UI.Imagen(raiz, "Bandeja", Nivel3UI.Spr("panel_beige"), new Vector2(-40f, -470f), new Vector2(1280f, 168f));
            bandeja.type = Image.Type.Sliced;
            bandeja.color = new Color(0.91f, 0.78f, 0.58f, 0.94f);

            const float anchoCarta = 176f;
            const float altoCarta = 142f;
            const float hueco = 14f;
            float total = Orden.Length * anchoCarta + (Orden.Length - 1) * hueco;
            float x = -total * 0.5f + anchoCarta * 0.5f - 70f;

            posicionesGema = new Vector2[Orden.Length];

            for (int i = 0; i < Orden.Length; i++)
            {
                IngredientKind tipo = Orden[i];
                Ing info = catalogo[tipo];
                posicionesGema[i] = new Vector2(x, -468f + 24f);

                var carta = Nivel3UI.Imagen(raiz, "Carta_" + tipo, Nivel3UI.Spr("panel_beige"), new Vector2(x, -468f), new Vector2(anchoCarta, altoCarta));
                carta.type = Image.Type.Sliced;
                carta.color = Color.Lerp(Color.white, Nivel3UI.Hex(PastelCarta[i]), 0.65f);
                carta.raycastTarget = true;
                var sombra = carta.gameObject.AddComponent<Shadow>();
                sombra.effectColor = new Color(0.28f, 0.16f, 0.08f, 0.28f);
                sombra.effectDistance = new Vector2(0f, -4f);

                var boton = carta.gameObject.AddComponent<Button>();
                boton.targetGraphic = carta;
                boton.navigation = new Navigation { mode = Navigation.Mode.None };
                IngredientKind elegido = tipo;
                boton.onClick.AddListener(() => Elegir(elegido));
                carta.gameObject.AddComponent<HoverScale>().scale = 1.05f;

                Nivel3UI.Imagen(carta.transform, "Gema", Nivel3UI.Spr(info.sprite), new Vector2(0f, 24f), Vector2.one * 112f, true);
                var banda = Nivel3UI.Imagen(carta.transform, "Banda", Nivel3UI.Solido(), new Vector2(0f, -48f), new Vector2(anchoCarta - 18f, 40f));
                banda.color = info.color;
                Nivel3UI.Texto(carta.transform, info.nombre, 26, Color.white, new Vector2(0f, -48f), new Vector2(anchoCarta - 16f, 38f), TextAnchor.MiddleCenter, true);
                Nivel3UI.Texto(carta.transform, (i + 1).ToString(), 26, Nivel3UI.Hex("#6a4b32"), new Vector2(-62f, 48f), new Vector2(40f, 32f));

                BrilloCarta.Crear(carta.transform, anchoCarta, altoCarta, info.color);
                FrascoBrillante.Crear(carta.transform, 62f, 92f, info.color);
                x += anchoCarta + hueco;
            }
        }

        void ConstruirMarcadores()
        {
            // Sobre madera oscura el texto va claro; sobre el panel beige de siempre, oscuro
            bool madera = Nivel3UI.SpriteUI("placa_titulo") != null;
            Color texto = madera ? Nivel3UI.Hex("#f3e4c4") : Nivel3UI.Hex("#5a3b24");
            Color textoPuntos2 = madera ? Nivel3UI.Hex("#e6c98b") : Nivel3UI.Hex("#8a5a20");
            Color sombraTexto = new Color(0.1f, 0.05f, 0.03f, 0.7f);

            // Arriba a la izquierda: el nombre del nivel y el botón del mapa
            var placaNivel = Nivel3UI.Placa(raiz, "placa_titulo", new Vector2(-690f, 398f), madera ? new Vector2(460f, 137f) : new Vector2(450f, 108f));
            var nombreNivel = Nivel3UI.Texto(placaNivel.transform, "Jardín de Luna", madera ? 40 : 44, texto, Vector2.zero, new Vector2(330f, 90f));
            if (madera)
                Nivel3UI.Contorno(nombreNivel, sombraTexto, 1.6f);

            var mapa = Nivel3UI.BotonConArte(raiz, "boton_ancho", "Mapa", new Vector2(-790f, 282f), madera ? new Vector2(210f, 79f) : new Vector2(200f, 70f), PedirConfirmacionMapa, 29);
            mapa.transform.GetChild(0).GetComponent<RectTransform>().anchoredPosition = new Vector2(22f, 0f);
            Nivel3UI.Icono(mapa.transform, "puerta.png", new Vector2(-52f, 0f), 36f);

            // Arriba a la derecha: ronda y puntos, y los botones de pausa y de sonido
            var placaRonda = Nivel3UI.Placa(raiz, "placa_ronda", new Vector2(640f, 398f), madera ? new Vector2(330f, 125f) : new Vector2(350f, 116f));
            textoRonda = Nivel3UI.Texto(placaRonda.transform, "Ronda 1 / " + rondas, madera ? 36 : 40, texto, new Vector2(0f, 17f), new Vector2(260f, 44f));
            textoPuntos = Nivel3UI.Texto(placaRonda.transform, "Puntos: 0", madera ? 28 : 30, textoPuntos2, new Vector2(0f, -22f), new Vector2(260f, 36f));
            if (madera)
            {
                Nivel3UI.Contorno(textoRonda, sombraTexto, 1.5f);
                Nivel3UI.Contorno(textoPuntos, sombraTexto, 1.4f);
            }

            var pausa = Nivel3UI.BotonConArte(raiz, "boton_cuadrado", null, new Vector2(866f, 398f), new Vector2(112f, 110f), AlternarPausa);
            Nivel3UI.Icono(pausa.transform, "engranaje.png", Vector2.zero, 56f);
            botonPausa = pausa.gameObject;
            botonPausa.SetActive(false); // aparece cuando empieza el juego
        }

        void ConstruirMensajes()
        {
            textoToast = Nivel3UI.Texto(raiz, "", 62, Color.white, new Vector2(0f, 300f), new Vector2(1500f, 200f), TextAnchor.MiddleCenter, true);
            textoToast.color = new Color(1f, 1f, 1f, 0f);

            fogonazo = Nivel3UI.Imagen(raiz, "Fogonazo", Nivel3UI.Solido(), Vector2.zero, Vector2.zero);
            Nivel3UI.Estirar(fogonazo.rectTransform);
            fogonazo.color = new Color(1f, 0.55f, 0.2f, 0f);
        }

        void ConstruirPausa()
        {
            panelPausa = new GameObject("Pausa", typeof(RectTransform));
            panelPausa.transform.SetParent(raiz, false);
            Nivel3UI.Estirar(panelPausa.GetComponent<RectTransform>());

            var oscuro = Nivel3UI.Imagen(panelPausa.transform, "Oscuro", Nivel3UI.Solido(), Vector2.zero, Vector2.zero);
            Nivel3UI.Estirar(oscuro.rectTransform);
            oscuro.color = new Color(0.05f, 0.02f, 0.12f, 0.7f);
            oscuro.raycastTarget = true; // para que no se pueda pulsar nada de atrás

            var panel = Nivel3UI.Panel(panelPausa.transform, "Panel", Vector2.zero, new Vector2(700f, 700f));
            Nivel3UI.Texto(panel.transform, Nivel3Textos.PausaTitulo, 80, Nivel3UI.Hex("#5a3b24"), new Vector2(0f, 250f), new Vector2(600f, 100f));
            Nivel3UI.Boton(panel.transform, "Reanudar", new Vector2(0f, 90f), new Vector2(470f, 108f), AlternarPausa, 44);
            Nivel3UI.Boton(panel.transform, "Reiniciar", new Vector2(0f, -50f), new Vector2(470f, 108f), Reiniciar, 44);
            Nivel3UI.Boton(panel.transform, "Salir", new Vector2(0f, -190f), new Vector2(470f, 108f), Salir, 44);
            panelPausa.SetActive(false);
        }

        void ConstruirConfirmacion()
        {
            panelConfirmar = new GameObject("ConfirmarMapa", typeof(RectTransform));
            panelConfirmar.transform.SetParent(raiz, false);
            Nivel3UI.Estirar(panelConfirmar.GetComponent<RectTransform>());

            var oscuro = Nivel3UI.Imagen(panelConfirmar.transform, "Oscuro", Nivel3UI.Solido(), Vector2.zero, Vector2.zero);
            Nivel3UI.Estirar(oscuro.rectTransform);
            oscuro.color = new Color(0.05f, 0.02f, 0.12f, 0.75f);
            oscuro.raycastTarget = true;

            var panel = Nivel3UI.Panel(panelConfirmar.transform, "Panel", Vector2.zero, new Vector2(860f, 520f));
            var tinta = Nivel3UI.Hex("#5a3b24");
            Nivel3UI.Texto(panel.transform, Nivel3Textos.ConfirmarTitulo, 64, tinta, new Vector2(0f, 150f), new Vector2(780f, 90f));
            Nivel3UI.Texto(panel.transform, Nivel3Textos.ConfirmarTexto, 36, Nivel3UI.Hex("#6a4b32"), new Vector2(0f, 40f), new Vector2(740f, 130f));
            Nivel3UI.Boton(panel.transform, Nivel3Textos.ConfirmarSeguir, new Vector2(-200f, -150f), new Vector2(360f, 100f), CerrarConfirmacion, 34);
            Nivel3UI.Boton(panel.transform, Nivel3Textos.ConfirmarSalir, new Vector2(200f, -150f), new Vector2(360f, 100f), Salir, 34);
            panelConfirmar.SetActive(false);
        }

        /// <summary>El botón Mapa no saca al jugador de golpe: primero le pregunta, con el juego en pausa.</summary>
        void PedirConfirmacionMapa()
        {
            if (!partidaEnCurso || pausado || confirmando)
                return;

            confirmando = true;
            pausado = true;
            panelConfirmar.SetActive(true);
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        void CerrarConfirmacion()
        {
            if (!confirmando)
                return;

            confirmando = false;
            pausado = false;
            panelConfirmar.SetActive(false);
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void ConstruirBienvenida()
        {
            panelBienvenida = new GameObject("Bienvenida", typeof(RectTransform));
            panelBienvenida.transform.SetParent(raiz, false);
            Nivel3UI.Estirar(panelBienvenida.GetComponent<RectTransform>());

            // Overlay oscuro con tono mágico
            var oscuro = Nivel3UI.Imagen(panelBienvenida.transform, "Oscuro", Nivel3UI.Solido(), Vector2.zero, Vector2.zero);
            Nivel3UI.Estirar(oscuro.rectTransform);
            oscuro.color = new Color(0.03f, 0.01f, 0.14f, 0.88f);
            oscuro.raycastTarget = true;

            // Aura dorada grande detrás del panel
            var haloExt = Nivel3UI.Imagen(panelBienvenida.transform, "HaloExt", Nivel3UI.LuzSuave(),
                new Vector2(0f, -10f), new Vector2(1800f, 1400f));
            haloExt.color = new Color(0.9f, 0.6f, 0.1f, 0.18f);

            // Halo interior más intenso
            var haloInt = Nivel3UI.Imagen(panelBienvenida.transform, "HaloInt", Nivel3UI.LuzSuave(),
                new Vector2(0f, -10f), new Vector2(1380f, 1050f));
            haloInt.color = new Color(1f, 0.82f, 0.25f, 0.32f);

            // Panel / pergamino
            var tinta = Nivel3UI.Hex("#5a3b24");
            var panel = Nivel3UI.Panel(panelBienvenida.transform, "Tarjeta", new Vector2(0f, -10f), new Vector2(1240f, 880f));

            // Estrellas decorativas en las cuatro esquinas del panel
            var estrellaSpr = FrascoBrillante.Estrella();
            var posEsq = new Vector2[] {
                new Vector2(-590f,  420f), new Vector2(590f,  420f),
                new Vector2(-590f, -450f), new Vector2(590f, -450f)
            };
            var colEsq = new Color[] {
                Nivel3UI.Hex("#ffd86b"), Nivel3UI.Hex("#a0d8ff"),
                Nivel3UI.Hex("#d4a0ff"), Nivel3UI.Hex("#ffd86b")
            };
            var esqImgs = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var gEsq = Nivel3UI.Imagen(panelBienvenida.transform, "GlowEsq" + i, Nivel3UI.LuzSuave(),
                    posEsq[i], new Vector2(260f, 260f));
                gEsq.color = new Color(colEsq[i].r, colEsq[i].g, colEsq[i].b, 0.45f);
                esqImgs[i] = Nivel3UI.Imagen(panelBienvenida.transform, "EstEsq" + i, estrellaSpr,
                    posEsq[i], new Vector2(100f, 100f));
                esqImgs[i].color = colEsq[i];
            }

            // Resplandor cálido detrás del título "Jardín de Luna"
            var haloTitulo = Nivel3UI.Imagen(panel.transform, "HaloTitulo", Nivel3UI.LuzSuave(),
                new Vector2(0f, 230f), new Vector2(980f, 200f));
            haloTitulo.color = new Color(1f, 0.78f, 0.08f, 0.28f);
            haloTitulo.transform.SetAsFirstSibling();

            Nivel3UI.Texto(panel.transform, Nivel3Textos.BienvenidaTitulo, 58, tinta, new Vector2(0f, 340f), new Vector2(1100f, 80f));
            var nivel = Nivel3UI.Texto(panel.transform, Nivel3Textos.BienvenidaNivel, 110, Nivel3UI.Hex("#d98c1f"), new Vector2(0f, 230f), new Vector2(1100f, 130f), TextAnchor.MiddleCenter, true);
            nivel.color = Nivel3UI.Hex("#ffd86b");
            Nivel3UI.Texto(panel.transform, Nivel3Textos.BienvenidaFrase, 34, Nivel3UI.Hex("#6a4b32"), new Vector2(0f, 120f), new Vector2(1000f, 90f));

            float y = 10f;
            foreach (string linea in Nivel3Textos.Instrucciones)
            {
                Nivel3UI.Texto(panel.transform, linea, 31, tinta, new Vector2(0f, y), new Vector2(1060f, 76f), TextAnchor.MiddleLeft);
                y -= 76f;
            }

            Nivel3UI.Boton(panel.transform, Nivel3Textos.BotonComenzar, new Vector2(0f, -330f), new Vector2(620f, 124f), Comenzar, 48);

            // Mariposa mágica que se pasea por la pantalla de bienvenida con halo más brillante
            var mariposaB = MariposaAnimada.Crear(panelBienvenida.transform, new Vector2[]
            {
                new Vector2(-500f,  380f),   // esquina superior izquierda del panel
                new Vector2( 500f,  380f),   // esquina superior derecha
                new Vector2(-200f,  420f),   // arriba centro-izquierda
                new Vector2( 200f,  380f),   // arriba centro-derecha
            });
            mariposaB.escala         = 0.65f;
            mariposaB.velocidad      = 170f;
            mariposaB.colorHalo      = new Color(0.75f, 0.5f, 1f, 0.55f);
            mariposaB.tamanoHalo     = 240f;
            mariposaB.frecuenciaChispa = 0.06f;

            StartCoroutine(AnimarBienvenida(panel.rectTransform, nivel.rectTransform));
            StartCoroutine(AnimarDecosBienvenida(haloExt, haloInt, haloTitulo, esqImgs));
        }

        IEnumerator AnimarDecosBienvenida(Image haloExt, Image haloInt, Image haloTitulo, Image[] esqs)
        {
            while (!empezar)
            {
                float t = Time.time;
                float latido  = 0.5f + 0.5f * Mathf.Sin(t * 1.5f);
                float latido2 = 0.5f + 0.5f * Mathf.Sin(t * 2.1f + 1f);

                if (haloExt  != null) { haloExt.color  = new Color(0.9f, 0.6f, 0.1f, 0.12f + 0.1f * latido); haloExt.rectTransform.localScale  = Vector3.one * (1f + 0.04f * latido); }
                if (haloInt  != null) { haloInt.color  = new Color(1f, 0.82f, 0.25f, 0.22f + 0.14f * latido2); haloInt.rectTransform.localScale = Vector3.one * (1f + 0.05f * latido2); }
                if (haloTitulo != null) haloTitulo.color = new Color(1f, 0.78f, 0.08f, 0.18f + 0.18f * latido);

                for (int i = 0; i < esqs.Length; i++)
                {
                    if (esqs[i] == null) continue;
                    float fase  = i * 1.57f;
                    float pulso = 0.5f + 0.5f * Mathf.Sin(t * 2.4f + fase);
                    float dir   = i % 2 == 0 ? 1f : -1f;
                    esqs[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 28f * dir);
                    esqs[i].rectTransform.localScale    = Vector3.one * (0.88f + 0.26f * pulso);
                    esqs[i].color = new Color(esqs[i].color.r, esqs[i].color.g, esqs[i].color.b, 0.7f + 0.3f * pulso);
                }
                yield return null;
            }
        }

        void ConstruirAudio()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            musica = Bucle("ambiente");
            burbujasSonido = Bucle("burbujas");
            AplicarAudio();
        }

        AudioSource Bucle(string nombre)
        {
            var clip = Resources.Load<AudioClip>("FluxLab/Audio/" + nombre);
            if (clip == null)
                return null;
            var fuente = gameObject.AddComponent<AudioSource>();
            fuente.clip = clip;
            fuente.loop = true;
            fuente.playOnAwake = false;
            fuente.Play();
            return fuente;
        }

        /// <summary>Pone el volumen de la música y los efectos según lo que el jugador tenga activado.</summary>
        void AplicarAudio()
        {
            if (musica != null)
                musica.volume = 0.28f * AjustesJuego.NivelMusica;
            if (burbujasSonido != null)
                burbujasSonido.volume = 0.12f * AjustesJuego.NivelEfectos;
            if (rayaAudio != null)
                rayaAudio.SetActive(!AjustesJuego.MusicaActiva && !AjustesJuego.EfectosActivos);
        }

        /// <summary>Botón de audio: apaga todo el sonido (música y efectos), o lo vuelve a encender si estaba apagado.</summary>
        void AlternarAudio()
        {
            bool algoSuena = AjustesJuego.MusicaActiva || AjustesJuego.EfectosActivos;
            AjustesJuego.MusicaActiva = !algoSuena;
            AjustesJuego.EfectosActivos = !algoSuena;
            AplicarAudio();
            Sonar("click", 0.6f);
        }

        void ConstruirBotonAudio()
        {
            // Debajo del engranaje; se construye al final para quedar por encima de la bienvenida y la pausa.
            var boton = Nivel3UI.BotonConArte(raiz, "boton_cuadrado", null, new Vector2(866f, 288f), new Vector2(112f, 110f), AlternarAudio);
            boton.gameObject.name = "BotonAudio";
            Nivel3UI.Icono(boton.transform, "sonido.png", Vector2.zero, 56f);

            // Una raya roja tachando el altavoz cuando todo está en silencio
            var raya = Nivel3UI.Imagen(boton.transform, "Raya", Nivel3UI.Solido(), Vector2.zero, new Vector2(84f, 9f));
            raya.color = new Color(0.9f, 0.2f, 0.2f, 1f);
            raya.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            rayaAudio = raya.gameObject;
            AplicarAudio();
        }

        void Sonar(string nombre, float volumen = 0.85f)
        {
            if (!AjustesJuego.EfectosActivos)
                return;
            var clip = Resources.Load<AudioClip>("FluxLab/Audio/" + nombre);
            if (clip != null)
                sfx.PlayOneShot(clip, volumen * AjustesJuego.NivelEfectos);
        }

        // =====================================================================================
        // Control de la partida
        // =====================================================================================

        void Update()
        {
            AnimarVidas();
            poderes.Animar(escudoArmado);

            if (!partidaEnCurso)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (confirmando)
                    CerrarConfirmacion();
                else
                    AlternarPausa();
            }

            if (!entradaAbierta || pausado)
                return;

            for (int i = 0; i < Orden.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                    Elegir(Orden[i]);
            }

            if (Input.GetKeyDown(KeyCode.Backspace))
                Vaciar();
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        /// <summary>
        /// Espera a que el jugador confirme la bienvenida y ejecuta las rondas hasta completar el nivel o agotar las vidas.
        /// </summary>
        IEnumerator Partida()
        {
            yield return new WaitUntil(() => empezar);
            yield return DesvanecerBienvenida();
            yield return ConteoInicial();

            partidaEnCurso = true;
            poderes.Mostrar();
            botonPausa.SetActive(true);

            for (int r = 1; r <= rondas; r++)
            {
                rondaActual = r;
                ActualizarMarcadores();
                yield return IntroRonda(r);
                yield return JugarRonda(r);
                if (vidasRestantes <= 0)
                    break;
            }

            partidaEnCurso = false;
            poderes.Ocultar();
            botonPausa.SetActive(false);
            yield return Final();
        }

        IEnumerator IntroRonda(int ronda)
        {
            int i = ModoDe(ronda) - 1;
            Mensaje("<size=70>" + Nivel3Textos.TituloRonda[i] + "</size>\n<size=40>" + Nivel3Textos.SubtituloRonda[i] + "</size>",
                Nivel3UI.Hex("#ffd86b"), 2.6f);
            yield return new WaitForSeconds(2.7f);
        }

        /// <summary>Qué tipo de ronda toca: 1 completa, 2 uno por uno, 3 solo sombras.</summary>
        static int ModoDe(int ronda)
        {
            return ((ronda - 1) % 3) + 1;
        }

        /// <summary>
        /// Coordina los intentos de una receta. Una respuesta correcta da puntos y un fallo consume una vida antes de un posible reintento.
        /// </summary>
        IEnumerator JugarRonda(int ronda)
        {
            SortearReceta();
            CambiarColorLamparas(ModoDe(ronda) - 1);
            int fallosRonda = 0;
            float inicioRonda = Time.time;

            while (true)
            {
                yield return MostrarReceta(ronda);

                resultado = Resultado.Pendiente;
                colocados = 0;
                LimpiarHuecos();
                entradaAbierta = true;
                Mensaje(Nivel3Textos.TuTurno, Color.white, 2.2f);

                while (resultado == Resultado.Pendiente)
                    yield return null;
                entradaAbierta = false;

                if (resultado == Resultado.Acierto)
                {
                    puntos += Mathf.Max(25, 100 - 25 * fallosRonda);
                    rondasGanadas++;
                    rachaConsActual++;
                    rachaConsMax = Mathf.Max(rachaConsMax, rachaConsActual);
                    tiempoTotalRondas += Time.time - inicioRonda;
                    ActualizarMarcadores();
                    caldero.Triunfo();
                    ReaccionarLamparas(new Color(1f, 0.85f, 0.3f), 1f);
                    mariposa.Atraer(caldero.Boca + new Vector2(0f, 90f), true);   // de premio
                    magnus.Poner(Nivel3Magnus.Animo.Festeja, 0.72f);
                    mishi.Celebrar();
                    StartCoroutine(FuegosArtificiales());
                    Sonar("acierto");
                    Sonar("hechizo", 0.5f);
                    Mensaje(Nivel3Textos.Elegir(Nivel3Textos.RondaCompleta), Nivel3UI.Hex("#9dff8a"), 2.2f);
                    yield return new WaitForSeconds(2.4f);
                    LimpiarHuecos();
                    yield break;
                }

                // Se equivocó: el caldero explota y se rompe un frasco de vida
                fallosRonda++;
                fallosTotales++;
                RomperVida();
                caldero.Explotar();
                foreach (var lampara in lamparas)
                    lampara.Sacudir();
                if (!AjustesJuego.ReducirImpactos)
                {
                    StartCoroutine(Fogonazo());
                    StartCoroutine(Sacudir(0.55f, 14f));
                }
                magnus.Poner(Nivel3Magnus.Animo.SeEquivoca, 0.55f);
                mishi.Maullar();
                rachaConsActual = 0;
                Sonar("error");
                if (vidasRestantes > 0)
                    Mensaje("¡Crack! Quedan " + vidasRestantes + " frasco" + (vidasRestantes == 1 ? "." : "s."), Nivel3UI.Hex("#ff8a66"), 2.4f);
                else
                    Mensaje("¡Ay, nooo! Se acabaron los frascos...", Nivel3UI.Hex("#ff4444"), 2.8f);
                LimpiarHuecos();
                yield return new WaitForSeconds(vidasRestantes <= 0 ? 3f : 2.6f);
                if (vidasRestantes <= 0)
                    yield break;
            }
        }

        /// <summary>
        /// Configura el pergamino según el modo de ronda y programa las distracciones mientras el jugador observa.
        /// </summary>
        IEnumerator MostrarReceta(int ronda)
        {
            int modo = ModoDe(ronda);
            pergamino.Preparar(largo);
            pergamino.PonerTitulo("La receta");
            pergamino.PonerIndicacion(Nivel3Textos.IndicacionPergamino[modo - 1]);

            // Rondas 1 y 3 enseñan todo de golpe (la 3, solo en sombras); la 2 los va enseñando de uno en uno
            if (modo != 2)
            {
                for (int i = 0; i < largo; i++)
                    pergamino.MostrarGema(i, Nivel3UI.Spr(catalogo[receta[i]].sprite), catalogo[receta[i]].nombre, modo == 3);
            }

            pergamino.Enrollar();
            magnus.Poner(Nivel3Magnus.Animo.Observa, 0f);
            tiempoLento = false;
            memorizando = true;
            yield return pergamino.Abrir();

            // Mientras memorizas hay una distracción distinta en cada ronda:
            //   ronda 1: la mariposa se posa sobre el pergamino   ronda 2: el grillo salta de un lado a otro
            //   ronda 3: Mishi lanza varias bolas mágicas seguidas
            if (modo == 1)
                StartCoroutine(Distraccion(0.3f, 0));
            else if (modo == 2)
                StartCoroutine(Distraccion(0.4f, 1));
            else
                StartCoroutine(Distraccion(0.4f, 2));

            if (modo != 2)
            {
                float restante = segundos;
                while (restante > 0f)
                {
                    restante -= PasoMemoria;
                    pergamino.PonerTemporizador("Recuerda: " + Mathf.Max(0f, restante).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s",
                        Mathf.Clamp01(restante / segundos));
                    yield return null;
                }
            }
            else
            {
                for (int i = 0; i < largo; i++)
                {
                    pergamino.PonerTemporizador("Ingrediente " + (i + 1) + " de " + largo, -1f);
                    pergamino.MostrarGema(i, Nivel3UI.Spr(catalogo[receta[i]].sprite), catalogo[receta[i]].nombre, false);
                    Sonar("click", 0.5f);
                    float visible = 1.1f;
                    while (visible > 0f)
                    {
                        visible -= PasoMemoria;
                        yield return null;
                    }
                    pergamino.OcultarGema(i);
                    yield return new WaitForSeconds(0.35f);
                }
            }

            memorizando = false;
            pergamino.PonerTemporizador("", -1f);
            if (mariposa != null)
                mariposa.TerminarVisita();      // si estaba posada sobre el pergamino, se va antes de que se cierre
            yield return pergamino.Cerrar();
            pergamino.OcultarTodas();
            magnus.Poner(Nivel3Magnus.Animo.Quieto, 0f);
        }

        /// <param name="quien">0 = la mariposa, 1 = el grillo, 2 = Mishi</param>
        IEnumerator Distraccion(float espera, int quien)
        {
            yield return new WaitForSeconds(espera);
            if (!memorizando)
                yield break;

            if (quien == 0 && mariposa != null)
            {
                // Se posa sobre la receta, a la izquierda o a la derecha del centro, tapando parte
                float lado = Random.value < 0.5f ? -1f : 1f;
                mariposa.VisitarPergamino(new Vector2(20f + lado * 95f, 322f), 2.6f);
            }
            else if (quien == 1 && grillo != null)
            {
                grillo.Distraer(3);
            }
            else if (quien == 2 && mishi != null)
            {
                mishi.DistraerVarias(3);
            }
        }

        void SortearReceta()
        {
            var bolsa = new List<IngredientKind>(Orden);
            for (int i = 0; i < bolsa.Count; i++)
            {
                int otro = Random.Range(i, bolsa.Count);
                IngredientKind tmp = bolsa[i];
                bolsa[i] = bolsa[otro];
                bolsa[otro] = tmp;
            }

            receta.Clear();
            receta.AddRange(bolsa.GetRange(0, largo));
        }

        // =====================================================================================
        // Lo que hace el jugador
        // =====================================================================================

        // Valida las condiciones de la ayuda antes de gastarla. La misma barra se reutiliza en los otros niveles.
        void UsarPoder(Poder poder)
        {
            if (!partidaEnCurso || pausado || confirmando || !poderes.Comprobar(poder, escudoArmado))
                return;

            if (poder == Poder.Lento)
            {
                if (!memorizando)
                {
                    poderes.Avisar("Actívalo mientras se muestra la receta");
                    return;
                }
                if (poderes.Inventario.Gastar(poder))
                {
                    tiempoLento = true;
                    poderes.Avisar("Tiempo lento activado");
                    poderes.Refrescar(escudoArmado);
                }
                return;
            }

            if (!entradaAbierta || mirandoOtraVez)
            {
                poderes.Avisar("Úsalo cuando sea tu turno");
                return;
            }

            if (poder == Poder.Deshacer && colocados == 0)
            {
                poderes.Avisar("Todavía no echaste ingredientes");
                return;
            }

            if (!poderes.Inventario.Gastar(poder))
                return;

            switch (poder)
            {
                case Poder.Mirada:
                    StartCoroutine(OtraMirada());
                    break;
                case Poder.Pista:
                    poderes.Avisar("Siguiente ingrediente: " + catalogo[receta[colocados]].nombre);
                    break;
                case Poder.Deshacer:
                    colocados--;
                    gemasHuecos[colocados].enabled = false;
                    poderes.Avisar("Quitaste el último ingrediente");
                    break;
                case Poder.Escudo:
                    escudoArmado = true;
                    poderes.Avisar("El escudo protege el próximo error");
                    break;
            }
            poderes.Refrescar(escudoArmado);
        }

        // Vuelve a mostrar la receta completa y bloquea temporalmente la entrada de ingredientes.
        IEnumerator OtraMirada()
        {
            mirandoOtraVez = true;
            pergamino.PonerIndicacion("Otra mirada");
            for (int i = 0; i < largo; i++)
            {
                Ing ingrediente = catalogo[receta[i]];
                pergamino.MostrarGema(i, Nivel3UI.Spr(ingrediente.sprite), ingrediente.nombre, false);
            }

            yield return pergamino.Abrir();
            yield return new WaitForSeconds(2.1f);
            yield return pergamino.Cerrar();
            pergamino.OcultarTodas();
            mirandoOtraVez = false;
        }

        /// <summary>
        /// Comprueba el ingrediente de la posición actual y actualiza la mezcla, el escudo o el resultado del intento.
        /// </summary>
        void Elegir(IngredientKind tipo)
        {
            if (!entradaAbierta || pausado || confirmando || mirandoOtraVez)
                return;

            Ing info = catalogo[tipo];

            if (tipo != receta[colocados])
            {
                if (escudoArmado)
                {
                    escudoArmado = false;
                    poderes.Avisar("El escudo absorbió el error");
                    poderes.Refrescar(false);
                    return;
                }

                // Ingrediente equivocado: se acabó la mezcla
                entradaAbierta = false;
                resultado = Resultado.Fallo;
                return;
            }

            // Ingrediente correcto: entra al caldero y lo ilumina
            gemasHuecos[colocados].sprite = Nivel3UI.Spr(info.sprite);
            gemasHuecos[colocados].color = Color.white;
            gemasHuecos[colocados].enabled = true;
            StartCoroutine(Aparecer(gemasHuecos[colocados].rectTransform));
            colocados++;

            caldero.Hechizo(info.color);
            ReaccionarLamparas(info.color, 0.55f);
            mariposa.Atraer(caldero.Boca + new Vector2(0f, 90f));
            magnus.Poner(Nivel3Magnus.Animo.Remueve, 0.46f);
            Sonar("click");
            Sonar("hechizo", 0.3f);

            if (colocados >= largo)
            {
                entradaAbierta = false;
                resultado = Resultado.Acierto;
            }
            else
            {
                Mensaje(Nivel3Textos.Elegir(Nivel3Textos.AciertoIngrediente), Nivel3UI.Hex("#9dff8a"), 1.1f);
            }
        }

        void Vaciar()
        {
            if (!entradaAbierta || pausado || confirmando || mirandoOtraVez || colocados == 0)
                return;

            colocados = 0;
            LimpiarHuecos();
            Sonar("click");
            Mensaje(Nivel3Textos.CalderoLimpio, Color.white, 1.8f);
        }

        void LimpiarHuecos()
        {
            for (int i = 0; i < gemasHuecos.Length; i++)
                gemasHuecos[i].enabled = false;
        }

        // =====================================================================================
        // Pausa
        // =====================================================================================

        void AlternarPausa()
        {
            if (!partidaEnCurso || confirmando)
                return;

            pausado = !pausado;
            panelPausa.SetActive(pausado);
            Time.timeScale = pausado ? 0f : 1f;
            AudioListener.pause = pausado;
        }

        void Reiniciar()
        {
            SoltarTiempo();
            SceneManager.LoadScene("MesaDeAlquimia"); // vuelve a entrar al nivel 3
        }

        void Salir()
        {
            SoltarTiempo();
            SceneManager.LoadScene("MapaNiveles");
        }

        static void SoltarTiempo()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        // =====================================================================================
        // Bienvenida y final
        // =====================================================================================

        void Comenzar()
        {
            if (empezar)
                return;
            Sonar("click");
            Sonar("hechizo", 0.6f);
            empezar = true;
        }

        IEnumerator AnimarBienvenida(RectTransform tarjeta, RectTransform nombreNivel)
        {
            // Ráfaga inicial de partículas al aparecer
            var estrellaSpr = FrascoBrillante.Estrella();
            for (int i = 0; i < 22; i++)
            {
                float angulo = Random.Range(0f, Mathf.PI * 2f);
                float radio  = Random.Range(300f, 700f);
                Vector2 origen = new Vector2(Mathf.Cos(angulo) * radio, Mathf.Sin(angulo) * radio - 10f);
                Vector2 vel    = new Vector2(-origen.x, -origen.y).normalized * Random.Range(60f, 160f);
                Color c = Color.Lerp(new Color(1f, 0.88f, 0.3f), new Color(0.55f, 0.82f, 1f), Random.value);
                var p = Particula.Crear(panelBienvenida.transform, estrellaSpr, origen,
                    Vector2.one * Random.Range(20f, 48f), c, vel, 0f, Random.Range(1.2f, 2.2f), Random.Range(-120f, 120f), 0.15f);
                p.transform.SetSiblingIndex(1);
            }

            // La tarjeta aparece con un rebote suave
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.5f;
                float k = Mathf.Clamp01(t);
                float rebote = 1f + 0.12f * Mathf.Sin(k * Mathf.PI) * (1f - k);
                tarjeta.localScale = Vector3.one * (Mathf.SmoothStep(0.6f, 1f, k) * rebote);
                yield return null;
            }
            tarjeta.localScale = Vector3.one;

            // Mientras espera: el nombre respira y llueven estrellas + burbujas mágicas
            var burbujaSpr = FrascoQuebradizo.Disco();
            var coloresPart = new Color[]
            {
                new Color(1f,   0.9f,  0.4f,  1f),
                new Color(0.6f, 0.85f, 1f,    1f),
                new Color(0.9f, 0.5f,  1f,    1f),
                new Color(0.4f, 1f,    0.75f, 1f),
                new Color(1f,   0.6f,  0.85f, 1f),
            };
            var coloresBurbuja = new Color[]
            {
                new Color(0.5f, 0.8f, 1f,  0.55f),
                new Color(0.8f, 0.5f, 1f,  0.5f),
                new Color(0.4f, 1f,   0.8f,0.5f),
                new Color(1f,   0.85f,0.3f,0.5f),
            };
            float proxima       = 0f;
            float proximaBurbuja = 0f;
            while (!empezar)
            {
                nombreNivel.localScale = Vector3.one * (1f + 0.045f * Mathf.Sin(Time.time * 2.4f));
                proxima        -= Time.deltaTime;
                proximaBurbuja -= Time.deltaTime;

                // ---- Estrellas ----
                if (proxima <= 0f)
                {
                    proxima = Random.Range(0.055f, 0.095f);
                    Color c = coloresPart[Random.Range(0, coloresPart.Length)];
                    var est = Particula.Crear(panelBienvenida.transform, estrellaSpr,
                        new Vector2(Random.Range(-920f, 920f), Random.Range(-570f, -350f)),
                        Vector2.one * Random.Range(22f, 60f), c,
                        new Vector2(Random.Range(-40f, 40f), Random.Range(100f, 240f)),
                        0f, Random.Range(2.2f, 4.5f), Random.Range(-70f, 70f), 0.18f);
                    est.transform.SetSiblingIndex(1);

                    if (Random.value < 0.28f)
                    {
                        Color c2 = coloresPart[Random.Range(0, coloresPart.Length)];
                        var est2 = Particula.Crear(panelBienvenida.transform, estrellaSpr,
                            new Vector2(Random.Range(-920f, 920f), Random.Range(380f, 560f)),
                            Vector2.one * Random.Range(16f, 36f), c2,
                            new Vector2(Random.Range(-25f, 25f), Random.Range(-80f, -160f)),
                            0f, Random.Range(1.8f, 3f), Random.Range(-50f, 50f), 0.2f);
                        est2.transform.SetSiblingIndex(1);
                    }

                    if (Random.value < 0.18f)
                    {
                        float lx = Random.value < 0.5f ? Random.Range(-920f, -630f) : Random.Range(630f, 920f);
                        var flash = Particula.Crear(panelBienvenida.transform, estrellaSpr,
                            new Vector2(lx, Random.Range(-300f, 300f)),
                            Vector2.one * Random.Range(30f, 68f), new Color(1f, 1f, 0.85f, 0.9f),
                            new Vector2(Random.Range(-15f, 15f), Random.Range(20f, 60f)),
                            0f, Random.Range(0.9f, 1.6f), 0f, 0.4f);
                        flash.transform.SetSiblingIndex(1);
                    }
                }

                // ---- Burbujas flotantes ----
                if (proximaBurbuja <= 0f)
                {
                    proximaBurbuja = Random.Range(0.10f, 0.18f);
                    Color cb = coloresBurbuja[Random.Range(0, coloresBurbuja.Length)];
                    float lado = Random.Range(18f, 48f);
                    var bur = Particula.Crear(panelBienvenida.transform, burbujaSpr,
                        new Vector2(Random.Range(-920f, 920f), Random.Range(-560f, -300f)),
                        Vector2.one * lado, cb,
                        new Vector2(Random.Range(-22f, 22f), Random.Range(70f, 160f)),
                        -8f, Random.Range(2.5f, 4.5f), Random.Range(-18f, 18f), 0.3f);
                    bur.transform.SetSiblingIndex(1);
                }

                yield return null;
            }
        }

        IEnumerator DesvanecerBienvenida()
        {
            var grupo = panelBienvenida.AddComponent<CanvasGroup>();
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.45f;
                grupo.alpha = 1f - Mathf.Clamp01(t);
                panelBienvenida.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Clamp01(t));
                yield return null;
            }

            Destroy(panelBienvenida);
        }

        /// <summary>
        /// Calcula las estrellas, guarda el puntaje y comprueba si corresponde habilitar el siguiente nivel.
        /// </summary>
        IEnumerator Final()
        {
            bool sinVidas = vidasRestantes <= 0;
            int estrellas = sinVidas ? 0 : (fallosTotales == 0 ? 3 : fallosTotales <= 2 ? 2 : 1);
            AjustesJuego.RegistrarPuntaje(puntos, rondas);

            int logrosAntes = LogrosJuego.Mascara();
            bool desbloqueo = false;
            if (!sinVidas && AjustesJuego.NivelAlcanzado == Nivel)
            {
                AjustesJuego.AvanzarNivel();
                desbloqueo = true;
            }

            yield return new WaitForSeconds(0.4f);
            string premios = LogrosJuego.NombresNuevos(logrosAntes, LogrosJuego.Mascara());
            yield return Resultados(estrellas, desbloqueo, sinVidas, premios);
        }

        IEnumerator Resultados(int estrellas, bool desbloqueo, bool sinVidas, string premios)
        {
            // ── Fondo ──────────────────────────────────────────────────────────
            var panelRaiz = new GameObject("Resultados", typeof(RectTransform));
            panelRaiz.transform.SetParent(raiz, false);
            Nivel3UI.Estirar(panelRaiz.GetComponent<RectTransform>());

            var oscuro = Nivel3UI.Imagen(panelRaiz.transform, "Oscuro", Nivel3UI.Solido(), Vector2.zero, Vector2.zero);
            Nivel3UI.Estirar(oscuro.rectTransform);
            oscuro.color = new Color(0.03f, 0.01f, 0.14f, 0.90f);
            oscuro.raycastTarget = true;
            bool rapido = false;
            var clic = oscuro.gameObject.AddComponent<Button>();
            clic.transition = Selectable.Transition.None;
            clic.onClick.AddListener(() => rapido = true);

            // ── Título (placa arriba al centro) ────────────────────────────────
            var placaTitulo = Nivel3UI.Placa(panelRaiz.transform, "placa_titulo",
                new Vector2(0f, 440f), new Vector2(900f, 170f));
            bool madera = Nivel3UI.SpriteUI("placa_titulo") != null;
            Color crema = madera ? Nivel3UI.Hex("#f3e4c4") : Nivel3UI.Hex("#ffd86b");
            var texTitulo = Nivel3UI.Texto(placaTitulo.transform,
                sinVidas ? "¡Ay, nooo!" : (desbloqueo ? "¡Receta perfecta!" : Nivel3Textos.ResultadoTitulo),
                54, sinVidas ? Nivel3UI.Hex("#ff7a5a") : crema, new Vector2(0f, 24f), new Vector2(820f, 68f));
            if (madera) Nivel3UI.Contorno(texTitulo, new Color(0.1f, 0.05f, 0.02f, 0.8f), 2f);
            var texSub = Nivel3UI.Texto(placaTitulo.transform,
                NivelesTaller.De(Nivel).nombre + "  ·  Nivel " + Nivel,
                26, madera ? Nivel3UI.Hex("#d4b080") : Nivel3UI.Hex("#9a7a4a"),
                new Vector2(0f, -26f), new Vector2(820f, 36f));

            // ── Estrellas (placa horizontal) ───────────────────────────────────
            var placaEstrellas = Nivel3UI.Placa(panelRaiz.transform, "placa_titulo",
                new Vector2(0f, 272f), new Vector2(560f, 150f));
            var imagenesEstrella = new Image[3];
            Sprite sprEst = Nivel3UI.Spr("gem_yellow_star");
            for (int i = 0; i < 3; i++)
            {
                float ladoE = i == 1 ? 130f : 110f;
                Vector2 posE = new Vector2((i - 1) * 170f, i == 1 ? 8f : -4f);
                var huecoE = Nivel3UI.Imagen(placaEstrellas.transform, "Hueco" + i, sprEst, posE, Vector2.one * ladoE, true);
                huecoE.color = new Color(0.15f, 0.1f, 0.05f, 0.55f);
                imagenesEstrella[i] = Nivel3UI.Imagen(placaEstrellas.transform, "Estrella" + i, sprEst, posE, Vector2.one * ladoE, true);
                imagenesEstrella[i].color = new Color(0f, 0f, 0f, 0f);
            }

            // ── Rango (cintilla bajo estrellas) ────────────────────────────────
            string[] rangos = { "Aprendiz", "Alquimista Lunar", "Alquimista Lunar", "¡Maestro del Jardín!" };
            var cintaPlaca = Nivel3UI.Placa(panelRaiz.transform, "placa_ronda", new Vector2(0f, 158f), new Vector2(480f, 70f));
            var texRango = Nivel3UI.Texto(cintaPlaca.transform,
                sinVidas ? "¡A intentarlo de nuevo!" : rangos[Mathf.Clamp(estrellas, 0, 3)],
                32, Nivel3UI.Hex("#ffd86b"), Vector2.zero, new Vector2(440f, 56f));

            // ── Panel izquierdo: PUNTOS ────────────────────────────────────────
            var panelPts = Nivel3UI.Panel(panelRaiz.transform, "PanelPuntos", new Vector2(-590f, 20f), new Vector2(480f, 400f));
            panelPts.rectTransform.localScale = Vector3.zero;

            var tinka = Nivel3UI.Hex("#5a3b24");
            var encPts = Nivel3UI.Texto(panelPts.transform, "PUNTOS", 36, tinka,
                new Vector2(-76f, 148f), new Vector2(240f, 48f), TextAnchor.MiddleLeft);
            Nivel3UI.Imagen(panelPts.transform, "EstrellaPts", sprEst, new Vector2(108f, 148f), Vector2.one * 40f, true);

            var puntosNum = Nivel3UI.Texto(panelPts.transform, "0", 110, Nivel3UI.Hex("#b85a10"),
                new Vector2(0f, 30f), new Vector2(380f, 130f));
            puntosNum.gameObject.AddComponent<Outline>().effectColor = new Color(0.35f, 0.18f, 0.05f, 0.85f);

            int mejorAntes = AjustesJuego.MejorPuntaje;
            bool nuevoRecord = puntos > mejorAntes;
            var mejorTxt = Nivel3UI.Texto(panelPts.transform, "Mejor puntaje: " + (nuevoRecord ? puntos : mejorAntes),
                26, Nivel3UI.Hex("#7a5a3a"), new Vector2(0f, -68f), new Vector2(380f, 36f));

            // Sello ¡NUEVO RÉCORD!
            var selloGo = new GameObject("Sello", typeof(RectTransform));
            selloGo.transform.SetParent(panelPts.transform, false);
            var selloRT = selloGo.GetComponent<RectTransform>();
            selloRT.anchorMin = selloRT.anchorMax = new Vector2(0.5f, 0.5f);
            selloRT.anchoredPosition = new Vector2(118f, -125f);
            selloRT.sizeDelta = new Vector2(148f, 148f);
            selloRT.localRotation = Quaternion.Euler(0f, 0f, -14f);
            var selloBg = Nivel3UI.Imagen(selloGo.transform, "SelloBg", FrascoQuebradizo.Disco(),
                Vector2.zero, new Vector2(148f, 148f), false);
            selloBg.color = new Color(0.78f, 0.2f, 0.18f, nuevoRecord ? 0.95f : 0f);
            if (nuevoRecord)
            {
                Nivel3UI.Texto(selloGo.transform, "¡NUEVO\nRÉCORD!", 24, Color.white,
                    Vector2.zero, new Vector2(130f, 80f));
            }

            // ── Panel derecho: DESEMPEÑO ──────────────────────────────────────
            var panelDes = Nivel3UI.Panel(panelRaiz.transform, "PanelDesempeno", new Vector2(590f, 20f), new Vector2(480f, 400f));
            panelDes.rectTransform.localScale = Vector3.zero;

            Nivel3UI.Texto(panelDes.transform, "DESEMPEÑO", 36, tinka,
                new Vector2(0f, 148f), new Vector2(360f, 48f));

            // Filas de estadísticas
            float precisionPct = rondas > 0 ? 100f * rondasGanadas / rondas : 0f;
            float tiempoMedio  = rondasGanadas > 0 ? tiempoTotalRondas / rondasGanadas : 0f;
            var datos = new (Sprite icono, string etiqueta, string valor)[]
            {
                (Nivel3UI.SpriteDeArchivo("Menu/trofeo.png") ?? FrascoBrillante.Estrella(),
                    "Precisión",   Mathf.RoundToInt(precisionPct) + "%"),
                (Nivel3UI.LuzSuave(),
                    "Tiempo medio", tiempoMedio.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s"),
                (Nivel3UI.SpriteDeArchivo("Menu/corona.png") ?? FrascoQuebradizo.Disco(),
                    "Racha máxima", rachaConsMax + "/" + rondas),
                (Nivel3UI.SpriteDeArchivo("Menu/pocion.png") ?? FrascoQuebradizo.Disco(),
                    "Frascos",      vidasRestantes + "/" + TotalVidas),
            };
            var filaRects = new RectTransform[datos.Length];
            float[] filaY = { 68f, 2f, -64f, -130f };
            for (int f = 0; f < datos.Length; f++)
            {
                var filaGo = new GameObject("Fila" + f, typeof(RectTransform));
                filaGo.transform.SetParent(panelDes.transform, false);
                var fr = filaGo.GetComponent<RectTransform>();
                fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f);
                fr.anchoredPosition = new Vector2(0f, filaY[f]);
                fr.sizeDelta = new Vector2(400f, 56f);
                filaRects[f] = fr;
                fr.localScale = Vector3.zero;

                var fondoFila = Nivel3UI.Imagen(fr, "FondoF", Nivel3UI.Solido(), Vector2.zero, new Vector2(380f, 52f), false);
                fondoFila.color = new Color(0.55f, 0.35f, 0.2f, 0.12f);
                Nivel3UI.Imagen(fr, "Icono", datos[f].icono, new Vector2(-160f, 0f), new Vector2(38f, 38f), true);
                var txEt = Nivel3UI.Texto(fr, datos[f].etiqueta, 25, tinka, new Vector2(-16f, 0f), new Vector2(220f, 40f), TextAnchor.MiddleLeft);
                var txVal = Nivel3UI.Texto(fr, datos[f].valor, 28, Nivel3UI.Hex("#b85a10"), new Vector2(122f, 0f), new Vector2(130f, 40f), TextAnchor.MiddleRight);
                txVal.fontStyle = FontStyle.Bold;
            }

            if (premios.Length > 0)
            {
                var placaPremios = Nivel3UI.Placa(panelRaiz.transform, "placa_ronda",
                    new Vector2(-590f, -250f), new Vector2(480f, 76f));
                Nivel3UI.Texto(placaPremios.transform, "Desbloqueaste " + premios + ".", 26,
                    Nivel3UI.Hex("#ffd86b"), Vector2.zero, new Vector2(450f, 62f));
            }

            if (desbloqueo && !sinVidas)
            {
                var placaNivel = Nivel3UI.Placa(panelRaiz.transform, "placa_ronda",
                    new Vector2(590f, -250f), new Vector2(480f, 76f));
                Nivel3UI.Texto(placaNivel.transform, "¡Desbloqueado: " + NivelesTaller.De(Nivel + 1).nombre + "!", 26,
                    Nivel3UI.Hex("#ffd86b"), Vector2.zero, new Vector2(450f, 62f));
            }

            // ── Magnus 3D ─────────────────────────────────────────────────────
            RenderTexture rtMagnus = Resources.Load<RenderTexture>("Personaje/Magnus_RT");
            if (rtMagnus != null && magnus != null && magnus.Es3D && magnus.Animador3D != null)
            {
                var goMagnusRes = new GameObject("MagnusRes3D", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                goMagnusRes.transform.SetParent(panelRaiz.transform, false);
                var imgMR = goMagnusRes.GetComponent<RawImage>();
                imgMR.texture = rtMagnus;
                imgMR.raycastTarget = false;
                var rtR = imgMR.rectTransform;
                rtR.anchorMin = rtR.anchorMax = new Vector2(0.5f, 0.5f);
                rtR.pivot = new Vector2(0.5f, 0f);
                float altoM = 600f;
                float propM = (float)rtMagnus.width / Mathf.Max(1, rtMagnus.height);
                rtR.sizeDelta = new Vector2(altoM * propM, altoM);
                rtR.anchoredPosition = new Vector2(-50f, -430f);
                magnus.Animador3D.ResetTrigger("Caldero");
                magnus.Animador3D.ResetTrigger("Explosion");
                magnus.Animador3D.ResetTrigger("Baile");
                magnus.Animador3D.SetTrigger(sinVidas ? "Explosion" : "Baile");
            }

            // ── Mishi celebrando (animación 2D real) ──────────────────────────
            StartCoroutine(MishiResultados(panelRaiz.transform, sinVidas));

            // ── Mariposa volando por la pantalla de resultados ────────────────
            StartCoroutine(MariposaResultados(panelRaiz.transform));

            // ── Botones ───────────────────────────────────────────────────────
            var botonesRT = Nivel3UI.Vacio(panelRaiz.transform, "Botones", new Vector2(0f, -460f), new Vector2(1600f, 110f));
            botonesRT.localScale = Vector3.zero;
            // Siguiente nivel siempre visible si ya se superó este nivel (no solo al desbloquearlo por primera vez)
            bool hayNivelSig = !sinVidas && AjustesJuego.NivelAlcanzado > Nivel && Nivel < 5;
            if (hayNivelSig)
            {
                // 4 botones: Menú | Reintentar | Siguiente | Mapa
                Nivel3UI.Boton(botonesRT, "Menú",           new Vector2(-570f, 0f), new Vector2(240f, 100f), Salir, 34);
                Nivel3UI.Boton(botonesRT, "Reintentar",     new Vector2(-295f, 0f), new Vector2(280f, 100f), Reiniciar, 34);
                Nivel3UI.Boton(botonesRT, "Siguiente nivel",new Vector2( 20f,  0f), new Vector2(340f, 100f),
                    () => { SoltarTiempo(); SceneManager.LoadScene("MapaNiveles"); }, 34);
                Nivel3UI.Boton(botonesRT, "Mapa",           new Vector2( 390f, 0f), new Vector2(240f, 100f), Salir, 34);
            }
            else
            {
                // 3 botones: Menú | Reintentar | Mapa
                Nivel3UI.Boton(botonesRT, "Menú",       new Vector2(-390f, 0f), new Vector2(260f, 100f), Salir, 36);
                Nivel3UI.Boton(botonesRT, "Reintentar", new Vector2(   0f, 0f), new Vector2(300f, 100f), Reiniciar, 36);
                Nivel3UI.Boton(botonesRT, "Mapa",       new Vector2( 390f, 0f), new Vector2(260f, 100f), Salir, 36);
            }

            // ════════════════ Secuencia de animación ════════════════════════
            float Paso() => Time.deltaTime * (rapido ? 7f : 1f);

            // 1. Paneles entran escalando
            float t = 0f;
            while (t < 1f) { t = Mathf.Min(1f, t + Paso() / 0.4f); panelPts.rectTransform.localScale = Vector3.one * SmoothRebote(t); yield return null; }
            t = 0f;
            while (t < 1f) { t = Mathf.Min(1f, t + Paso() / 0.4f); panelDes.rectTransform.localScale = Vector3.one * SmoothRebote(t); yield return null; }

            // 2. Estrellas se encienden una por una
            Sonar("hechizo", 0.6f);
            for (int i = 0; i < estrellas; i++)
            {
                yield return new WaitForSeconds(rapido ? 0.08f : 0.5f);
                imagenesEstrella[i].color = Color.white;
                StartCoroutine(Aparecer(imagenesEstrella[i].rectTransform));
                Sonar("acierto", 0.7f);
                Vector2 posEst = imagenesEstrella[i].rectTransform.anchoredPosition;
                for (int c = 0; c < 16; c++)
                {
                    float ang = c * Mathf.PI * 2f / 16f;
                    float sp  = Random.Range(200f, 420f);
                    Particula.Crear(panelRaiz.transform, FrascoBrillante.Estrella(),
                        (Vector2)placaEstrellas.rectTransform.anchoredPosition + posEst,
                        Vector2.one * Random.Range(20f, 42f), new Color(1f, 0.92f, 0.5f),
                        new Vector2(Mathf.Cos(ang)*sp, Mathf.Sin(ang)*sp),
                        300f, Random.Range(0.6f, 1.1f), Random.Range(-250f, 250f), 0.12f);
                }
            }

            // 3. Puntos cuentan hacia arriba
            yield return new WaitForSeconds(rapido ? 0.05f : 0.3f);
            float elapsed = 0f;
            float durPts = rapido ? 0.2f : 1.4f;
            while (elapsed < durPts)
            {
                elapsed += Time.deltaTime;
                int mostrar = Mathf.RoundToInt(Mathf.Lerp(0, puntos, elapsed / durPts));
                puntosNum.text = mostrar.ToString();
                yield return null;
            }
            puntosNum.text = puntos.ToString();

            // 4. Filas de desempeño aparecen una por una
            for (int f = 0; f < filaRects.Length; f++)
            {
                yield return new WaitForSeconds(rapido ? 0.04f : 0.22f);
                t = 0f;
                var fr = filaRects[f];
                while (t < 1f) { t = Mathf.Min(1f, t + Paso() / 0.25f); fr.localScale = Vector3.one * SmoothRebote(t); yield return null; }
            }

            // 5. Botones entran
            yield return new WaitForSeconds(rapido ? 0.05f : 0.3f);
            t = 0f;
            while (t < 1f) { t = Mathf.Min(1f, t + Paso() / 0.35f); botonesRT.localScale = Vector3.one * SmoothRebote(t); yield return null; }

            // 6. Lluvia festiva de estrellas de colores mientras decide
            var sprStar = FrascoBrillante.Estrella();
            var sprGlow = Nivel3UI.LuzSuave();
            float nextEfecto = 0f;
            while (panelRaiz != null)
            {
                // Estrella mágica cayendo desde arriba (blanca/dorada, no de colores)
                Color cEst = Color.Lerp(new Color(1f, 0.95f, 0.5f, 1f), new Color(1f, 1f, 0.95f, 1f), Random.value);
                float ladoEst = Random.Range(18f, 42f);
                float xEst = Random.Range(-950f, 950f);
                // Halo suave
                Particula.Crear(panelRaiz.transform, sprGlow,
                    new Vector2(xEst, 580f), Vector2.one * (ladoEst * 2.2f),
                    new Color(cEst.r, cEst.g, cEst.b, 0.4f),
                    new Vector2(Random.Range(-25f, 25f), Random.Range(-150f, -260f)),
                    0f, Random.Range(3f, 5f), Random.Range(-40f, 40f), 0.4f)
                    .transform.SetSiblingIndex(1);
                // Estrella encima
                Particula.Crear(panelRaiz.transform, sprStar,
                    new Vector2(xEst, 580f), Vector2.one * ladoEst, cEst,
                    new Vector2(Random.Range(-25f, 25f), Random.Range(-150f, -270f)),
                    0f, Random.Range(3f, 4.5f), Random.Range(-90f, 90f), 0.5f)
                    .transform.SetSiblingIndex(1);

                // Cada poco: destello aleatorio en la pantalla
                nextEfecto -= Time.deltaTime;
                if (nextEfecto <= 0f)
                {
                    nextEfecto = Random.Range(0.3f, 0.7f);
                    Color cD = Color.Lerp(new Color(1f, 0.9f, 0.4f, 1f), new Color(0.95f, 1f, 1f, 1f), Random.value);
                    Vector2 pD = new Vector2(Random.Range(-820f, 820f), Random.Range(-450f, 450f));
                    Particula.Crear(panelRaiz.transform, sprGlow, pD, Vector2.one * 60f,
                        new Color(cD.r, cD.g, cD.b, 0.55f), Vector2.zero, 0f, 0.8f, 0f, 4f)
                        .transform.SetSiblingIndex(1);
                    for (int sc = 0; sc < 8; sc++)
                    {
                        float a = sc * Mathf.PI * 2f / 8f;
                        float sp = Random.Range(120f, 280f);
                        Particula.Crear(panelRaiz.transform, sprStar, pD,
                            Vector2.one * Random.Range(14f, 28f), cD,
                            new Vector2(Mathf.Cos(a)*sp, Mathf.Sin(a)*sp),
                            150f, Random.Range(0.5f, 1f), Random.Range(-150f, 150f), 0.15f)
                            .transform.SetSiblingIndex(1);
                    }
                }
                yield return new WaitForSeconds(0.1f);
            }
        }

        // Mishi celebrando en la pantalla de resultados (animación 2D con sus sprites reales)
        IEnumerator MishiResultados(Transform padre, bool triste)
        {
            // Fila "magia" para ganar, "dormir" cuando pierde (gestos simpáticos, no el RenderTexture)
            string fila = triste ? "dormir" : "magia";
            int frames = triste ? 6 : 7;
            var sprs = new Sprite[frames];
            for (int i = 0; i < frames; i++)
                sprs[i] = Resources.Load<Sprite>("FluxLab/Mishi/" + fila + "_" + i);
            if (sprs[0] == null) yield break;

            var go = new GameObject("MishiRes", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(padre, false);
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(270f, 270f);
            rt.anchoredPosition = new Vector2(760f, -430f);

            // Halo cálido detrás
            var haloGo = new GameObject("MishiHalo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            haloGo.transform.SetParent(go.transform, false);
            var haloImg = haloGo.GetComponent<Image>();
            haloImg.sprite = Nivel3UI.LuzSuave();
            haloImg.raycastTarget = false;
            var haloRT = haloGo.GetComponent<RectTransform>();
            haloRT.anchorMin = haloRT.anchorMax = new Vector2(0.5f, 0.5f);
            haloRT.pivot = new Vector2(0.5f, 0.5f);
            haloRT.sizeDelta = Vector2.one * 420f;
            haloRT.anchoredPosition = new Vector2(0f, 100f);
            haloImg.color = new Color(1f, 0.85f, 0.4f, 0.28f);
            haloGo.transform.SetAsFirstSibling();

            float fps = triste ? 7f : 11f;
            float chispaTimer = 0f;
            var est = FrascoBrillante.Estrella();

            while (go != null)
            {
                float t = Time.time;
                img.sprite = sprs[(int)(t * fps) % frames];

                // Rebote suave
                float rebote = 1f + 0.06f * Mathf.Sin(t * 3.5f);
                rt.localScale = new Vector3(1f, rebote, 1f);

                // Chispitas de estrellas doradas alrededor de Mishi
                chispaTimer -= Time.deltaTime;
                if (!triste && chispaTimer <= 0f)
                {
                    chispaTimer = Random.Range(0.14f, 0.28f);
                    Color c = Color.Lerp(new Color(1f, 0.95f, 0.5f), new Color(1f, 1f, 0.9f), Random.value);
                    c.a = 1f;
                    Particula.Crear(padre, est,
                        rt.anchoredPosition + new Vector2(Random.Range(-80f, 80f), Random.Range(20f, 160f)),
                        Vector2.one * Random.Range(10f, 20f), c,
                        new Vector2(Random.Range(-25f, 25f), Random.Range(20f, 60f)),
                        0f, Random.Range(0.7f, 1.3f), Random.Range(-120f, 120f), 0.15f)
                        .transform.SetSiblingIndex(1);
                }

                yield return null;
            }
        }

        // Mariposa animada que revolotea por la pantalla de resultados
        IEnumerator MariposaResultados(Transform padre)
        {
            var sprs = new Sprite[11];
            for (int i = 0; i < sprs.Length; i++)
                sprs[i] = Nivel3UI.SpriteOpcional("FluxLab/Mariposa/mariposa_" + i);
            if (sprs[0] == null) yield break;

            int[] ciclo = { 0, 1, 2, 3, 4, 3, 2, 1 };

            var go = new GameObject("MariposaRes", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(padre, false);
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(175f, 175f);

            // Halo de la mariposa
            var haloImg = Nivel3UI.Imagen(go.transform, "Halo", Nivel3UI.LuzSuave(), Vector2.zero, Vector2.one * 290f);
            haloImg.color = new Color(0.65f, 0.7f, 1f, 0.22f);
            haloImg.transform.SetAsFirstSibling();

            float fase = Random.Range(0f, Mathf.PI * 2f);
            float chispaTimer = 0f;
            var glow = Nivel3UI.LuzSuave();
            var est  = FrascoBrillante.Estrella();

            while (go != null)
            {
                float t = Time.time;
                // Vuelo sinusoidal por la parte superior de la pantalla
                float x = Mathf.Sin(t * 0.35f + fase) * 820f;
                float y = 350f + Mathf.Sin(t * 1.1f + fase * 0.5f) * 90f;
                rt.anchoredPosition = new Vector2(x, y);
                // Espejo según dirección
                float velX = Mathf.Cos(t * 0.35f + fase);
                rt.localScale = new Vector3(velX >= 0f ? 1f : -1f, 1f, 1f);
                // Animación de aleteo
                img.sprite = sprs[ciclo[(int)(t * 14f + fase) % ciclo.Length]];

                // Rastro de brillos
                chispaTimer -= Time.deltaTime;
                if (chispaTimer <= 0f)
                {
                    chispaTimer = Random.Range(0.08f, 0.16f);
                    Color c = Color.Lerp(new Color(0.7f, 0.8f, 1f), new Color(1f, 0.9f, 0.6f), Random.value);
                    Particula.Crear(padre, est,
                        rt.anchoredPosition + (Vector2)(Random.insideUnitCircle * 30f),
                        Vector2.one * Random.Range(10f, 20f), c,
                        new Vector2(Random.Range(-15f, 15f), Random.Range(-25f, -5f)),
                        -5f, Random.Range(0.6f, 1.1f), Random.Range(-90f, 90f), 0.1f)
                        .transform.SetSiblingIndex(1);
                }

                yield return null;
            }
        }

        // =====================================================================================
        // Efectos de pantalla
        // =====================================================================================

        void ActualizarMarcadores()
        {
            textoRonda.text = "Ronda " + rondaActual + " / " + rondas;
            textoPuntos.text = "Puntos: " + puntos;
        }

        void Mensaje(string texto, Color color, float segundosVisible)
        {
            if (toastCo != null)
                StopCoroutine(toastCo);
            toastCo = StartCoroutine(MensajeCo(texto, color, segundosVisible));
        }

        IEnumerator MensajeCo(string texto, Color color, float segundosVisible)
        {
            textoToast.text = texto;
            var rect = textoToast.rectTransform;

            // Entra creciendo
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.18f;
                float k = Mathf.Clamp01(t);
                rect.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, k);
                textoToast.color = new Color(color.r, color.g, color.b, k);
                yield return null;
            }

            rect.localScale = Vector3.one;
            textoToast.color = color;
            yield return new WaitForSeconds(Mathf.Max(0.1f, segundosVisible - 0.55f));

            // Y se desvanece
            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.35f;
                textoToast.color = new Color(color.r, color.g, color.b, 1f - Mathf.Clamp01(t));
                yield return null;
            }

            textoToast.color = new Color(color.r, color.g, color.b, 0f);
        }

        IEnumerator Fogonazo()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.45f;
                float resto = 1f - Mathf.Clamp01(t);
                fogonazo.color = new Color(1f, 0.55f, 0.2f, 0.5f * resto * resto);
                yield return null;
            }

            fogonazo.color = new Color(1f, 0.55f, 0.2f, 0f);
        }

        IEnumerator Sacudir(float duracion, float fuerza)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duracion;
                float resto = 1f - Mathf.Clamp01(t);
                Vector2 temblor = Random.insideUnitCircle * (fuerza * resto);
                mundo.anchoredPosition = temblor;
                capa.anchoredPosition = temblor;
                yield return null;
            }

            mundo.anchoredPosition = Vector2.zero;
            capa.anchoredPosition = Vector2.zero;
        }

        IEnumerator Aparecer(RectTransform rect)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.22f;
                rect.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
                yield return null;
            }

            rect.localScale = Vector3.one;
        }

        // Fuegos artificiales en el cielo al completar una receta
        IEnumerator FuegosArtificiales()
        {
            var spr  = FrascoBrillante.Estrella();
            var glow = Nivel3UI.LuzSuave();
            var colores = new Color[]
            {
                new Color(1f,   0.88f, 0.2f,  1f),  // dorado
                new Color(0.4f, 0.8f,  1f,    1f),  // azul celeste
                new Color(1f,   0.35f, 0.8f,  1f),  // rosa fuerte
                new Color(0.7f, 0.3f,  1f,    1f),  // violeta
                new Color(0.2f, 1f,    0.55f, 1f),  // verde esmeralda
                new Color(1f,   0.6f,  0.1f,  1f),  // naranja fuego
            };

            int disparos = Random.Range(4, 7);
            for (int d = 0; d < disparos; d++)
            {
                float cx = Random.Range(-680f, 680f);
                float cy = Random.Range(230f,  460f);
                Color c  = colores[Random.Range(0, colores.Length)];
                Color c2 = colores[Random.Range(0, colores.Length)]; // color secundario

                // Flash de entrada grande
                Particula.Crear(mundo, glow,
                    new Vector2(cx, cy), Vector2.one * 220f,
                    new Color(c.r, c.g, c.b, 0.95f),
                    Vector2.zero, 0f, 0.4f, 0f, 2.8f);

                // Corona principal: rayos largos
                int rayos = Random.Range(16, 22);
                for (int r = 0; r < rayos; r++)
                {
                    float ang   = r * Mathf.PI * 2f / rayos + Random.Range(-0.08f, 0.08f);
                    float speed = Random.Range(380f, 650f);
                    float lado  = Random.Range(26f, 48f);
                    Particula.Crear(mundo, spr,
                        new Vector2(cx, cy), Vector2.one * lado,
                        new Color(c.r, c.g, c.b, 0.95f),
                        new Vector2(Mathf.Cos(ang) * speed, Mathf.Sin(ang) * speed),
                        160f, Random.Range(0.8f, 1.4f), Random.Range(-200f, 200f), 0.2f);
                }

                // Chispas secundarias más pequeñas con color diferente
                for (int r = 0; r < 12; r++)
                {
                    float ang   = Random.Range(0f, Mathf.PI * 2f);
                    float speed = Random.Range(200f, 420f);
                    float lado  = Random.Range(14f, 24f);
                    Particula.Crear(mundo, spr,
                        new Vector2(cx + Random.Range(-20f, 20f), cy + Random.Range(-20f, 20f)),
                        Vector2.one * lado,
                        new Color(c2.r, c2.g, c2.b, 0.9f),
                        new Vector2(Mathf.Cos(ang) * speed, Mathf.Sin(ang) * speed),
                        200f, Random.Range(0.5f, 1f), Random.Range(-150f, 150f), 0.3f);
                }

                // Halo expansivo que crece y desaparece
                Particula.Crear(mundo, glow,
                    new Vector2(cx, cy), Vector2.one * 60f,
                    new Color(1f, 1f, 0.9f, 0.8f),
                    Vector2.zero, 0f, 0.7f, 0f, 3.5f);

                yield return new WaitForSeconds(Random.Range(0.22f, 0.45f));
            }
        }

        // =====================================================================================
        // Vidas (frascos de vida)
        // =====================================================================================

        void ConstruirVidas()
        {
            vidasRestantes = TotalVidas;
            imagenesVida = new Image[TotalVidas];
            relojRoturaVida = new float[TotalVidas];
            posicionVida = new Vector2[TotalVidas];

            // Fondo oscuro suave — no desentona con el escenario mágico
            var fondoVidas = Nivel3UI.Imagen(raiz, "FondoVidas", Nivel3UI.LuzSuave(),
                new Vector2(866f, 148f), new Vector2(230f, 220f));
            fondoVidas.color = new Color(0.04f, 0.02f, 0.18f, 0.72f);
            fondoVidas.raycastTarget = false;

            // Etiqueta dorada con contorno oscuro fuerte
            var etiqueta = Nivel3UI.Texto(raiz, "Vidas", 32, new Color(1f, 0.88f, 0.5f, 1f),
                new Vector2(866f, 220f), new Vector2(170f, 44f));
            Nivel3UI.Contorno(etiqueta, new Color(0.04f, 0.02f, 0.1f, 1f), 3f);

            // Sprite del frasco de vida
            Sprite spriteVida = Nivel3UI.SpriteDeArchivo("Menu/pocion.png");
            if (spriteVida == null)
                spriteVida = FrascoQuebradizo.Disco();

            float paso = 57f;
            float cx = 866f - (TotalVidas - 1) * paso * 0.5f;
            for (int i = 0; i < TotalVidas; i++)
            {
                relojRoturaVida[i] = -1f;
                posicionVida[i] = new Vector2(cx + i * paso, 143f);

                // Halo cálido grande detrás del frasco
                var glow = Nivel3UI.Imagen(raiz, "VidaGlow" + i, Nivel3UI.LuzSuave(),
                    posicionVida[i], new Vector2(100f, 100f));
                glow.color = new Color(1f, 0.42f, 0.08f, 0.5f);

                imagenesVida[i] = Nivel3UI.Imagen(raiz, "Vida" + i, spriteVida,
                    posicionVida[i], new Vector2(56f, 80f), true);
                imagenesVida[i].color = Color.white;
            }
        }

        void RomperVida()
        {
            if (vidasRestantes <= 0)
                return;
            vidasRestantes--;
            relojRoturaVida[vidasRestantes] = 0f;
            Sonar("error", 0.5f);
        }

        void AnimarVidas()
        {
            if (imagenesVida == null)
                return;

            for (int i = 0; i < imagenesVida.Length; i++)
            {
                if (relojRoturaVida[i] < 0f || relojRoturaVida[i] > DuracionRoturaVida)
                    continue;

                relojRoturaVida[i] += Time.deltaTime;
                float t = Mathf.Clamp01(relojRoturaVida[i] / DuracionRoturaVida);
                RectTransform rect = imagenesVida[i].rectTransform;

                if (t < 0.4f)
                {
                    float temblor = Mathf.Sin(relojRoturaVida[i] * 60f) * 5f;
                    rect.anchoredPosition = posicionVida[i] + new Vector2(temblor, 0f);
                }
                else
                {
                    float caida = (t - 0.4f) / 0.6f;
                    rect.anchoredPosition = posicionVida[i] + new Vector2(0f, -10f * caida);
                    rect.localRotation = Quaternion.Euler(0f, 0f, -80f * caida);
                    rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.82f, caida);
                    imagenesVida[i].color = Color.Lerp(Color.white,
                        new Color(0.42f, 0.40f, 0.38f, 0.4f), caida);
                }
            }
        }

        // =====================================================================================
        // Conteo 3, 2, 1, ¡Vamos, atentooo!
        // =====================================================================================

        IEnumerator ConteoInicial()
        {
            var velo = Nivel3UI.Imagen(raiz, "VeloConteo", Nivel3UI.Solido(), Vector2.zero, Vector2.zero);
            Nivel3UI.Estirar(velo.rectTransform);
            velo.color = new Color(0.04f, 0.02f, 0.1f, 0f);
            velo.raycastTarget = true;

            float fade = 0f;
            while (fade < 1f)
            {
                fade += Time.deltaTime / 0.25f;
                velo.color = new Color(0.04f, 0.02f, 0.1f, 0.68f * Mathf.Clamp01(fade));
                yield return null;
            }
            velo.color = new Color(0.04f, 0.02f, 0.1f, 0.68f);

            yield return MostrarNumero(velo.transform, "3", new Color(1f, 0.48f, 0.35f, 1f));
            yield return MostrarNumero(velo.transform, "2", new Color(1f, 0.82f, 0.35f, 1f));
            yield return MostrarNumero(velo.transform, "1", new Color(0.5f, 0.88f, 0.42f, 1f));
            yield return MostrarGrito(velo.transform, "¡Vamos, atentooo!", new Color(0.45f, 0.15f, 0.6f, 1f));

            fade = 0f;
            while (fade < 1f)
            {
                fade += Time.deltaTime / 0.3f;
                velo.color = new Color(0.04f, 0.02f, 0.1f, 0.68f * (1f - Mathf.Clamp01(fade)));
                yield return null;
            }
            Destroy(velo.gameObject);
        }

        IEnumerator MostrarNumero(Transform padre, string texto, Color color)
        {
            Sonar("click", 1f);
            var num = Nivel3UI.Texto(padre, texto, 240, color, new Vector2(0f, 40f), new Vector2(420f, 300f), TextAnchor.MiddleCenter, false);
            Nivel3UI.Contorno(num, new Color(0.1f, 0.05f, 0.12f, 1f), 6f);

            // Tres halos de distintos tamaños
            var haloA = Nivel3UI.Imagen(padre, "HaloA", FrascoQuebradizo.Disco(), new Vector2(0f, 40f), new Vector2(600f, 600f), false);
            var haloB = Nivel3UI.Imagen(padre, "HaloB", Nivel3UI.LuzSuave(),       new Vector2(0f, 40f), new Vector2(380f, 380f), false);
            haloA.color = haloB.color = new Color(color.r, color.g, color.b, 0f);

            // Tres anillos expansivos (glow)
            var glow = Nivel3UI.LuzSuave();
            var ring1 = Nivel3UI.Imagen(padre, "Ring1", glow, new Vector2(0f, 40f), Vector2.one * 150f, false);
            var ring2 = Nivel3UI.Imagen(padre, "Ring2", glow, new Vector2(0f, 40f), Vector2.one * 100f, false);
            var ring3 = Nivel3UI.Imagen(padre, "Ring3", glow, new Vector2(0f, 40f), Vector2.one * 60f,  false);
            ring1.color = new Color(color.r, color.g, color.b, 0.75f);
            ring2.color = new Color(1f, 1f, 0.9f, 0.9f);
            ring3.color = new Color(color.r, color.g, color.b, 0.9f);

            var sprEst  = FrascoBrillante.Estrella();
            var sprDisc = FrascoQuebradizo.Disco();

            // --- Ráfaga inicial: estrellas + burbujas + chispas ---
            // Corona de estrellas (24 rayos)
            for (int i = 0; i < 24; i++)
            {
                float ang   = i * Mathf.PI * 2f / 24f;
                float speed = Random.Range(220f, 480f);
                float lado  = Random.Range(18f, 40f);
                Color cr    = Color.Lerp(color, Color.white, Random.Range(0f, 0.45f));
                Particula.Crear(raiz, sprEst, new Vector2(0f, 40f), Vector2.one * lado, cr,
                    new Vector2(Mathf.Cos(ang) * speed, Mathf.Sin(ang) * speed),
                    140f, Random.Range(0.55f, 1.1f), Random.Range(-220f, 220f), 0.12f);
            }
            // Burbujas que suben (12)
            for (int i = 0; i < 12; i++)
            {
                float ox = Random.Range(-160f, 160f);
                float speedY = Random.Range(130f, 280f);
                float lado   = Random.Range(20f, 42f);
                Color cb = new Color(color.r * 0.7f + 0.3f, color.g * 0.7f + 0.3f, 1f, 0.7f);
                Particula.Crear(raiz, sprDisc, new Vector2(ox, 40f), Vector2.one * lado, cb,
                    new Vector2(Random.Range(-30f, 30f), speedY),
                    0f, Random.Range(0.8f, 1.6f), Random.Range(-25f, 25f), 0.3f);
            }
            // Chispas largas diagonales (8)
            for (int i = 0; i < 8; i++)
            {
                float ang   = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(380f, 650f);
                Particula.Crear(raiz, sprEst, new Vector2(Random.Range(-40f,40f), 40f),
                    Vector2.one * Random.Range(10f, 22f), new Color(1f, 1f, 0.85f, 0.95f),
                    new Vector2(Mathf.Cos(ang)*speed, Mathf.Sin(ang)*speed),
                    240f, Random.Range(0.4f, 0.75f), Random.Range(-300f, 300f), 0.08f);
            }
            // Destellos de colores secundarios (10)
            var colAlt = new Color[] {
                new Color(1f,0.9f,0.3f,1f), new Color(0.5f,0.8f,1f,1f),
                new Color(1f,0.4f,0.9f,1f), new Color(0.3f,1f,0.6f,1f)
            };
            for (int i = 0; i < 10; i++)
            {
                float ang   = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(150f, 300f);
                float lado  = Random.Range(22f, 46f);
                Particula.Crear(raiz, sprEst, new Vector2(Random.Range(-60f,60f), 40f), Vector2.one * lado,
                    colAlt[Random.Range(0, colAlt.Length)],
                    new Vector2(Mathf.Cos(ang)*speed, Mathf.Sin(ang)*speed),
                    100f, Random.Range(0.6f, 1.2f), Random.Range(-180f,180f), 0.2f);
            }

            float t = 0f;
            while (t < 0.9f)
            {
                t += Time.deltaTime;
                float k      = t / 0.9f;
                float entrada = Mathf.Clamp01(k / 0.32f);
                float salida  = Mathf.Clamp01((k - 0.74f) / 0.26f);
                float pulso   = 1f + 0.07f * Mathf.Sin(t * 20f) * Mathf.Clamp01(entrada);
                float escala  = Mathf.LerpUnclamped(2.8f, 1f, SmoothRebote(entrada)) * Mathf.Lerp(1f, 0.4f, salida) * pulso;

                num.rectTransform.localScale = Vector3.one * escala;
                num.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(entrada * 3f) * (1f - salida));

                // Halos late
                float lat = 0.5f + 0.5f * Mathf.Sin(t * 12f);
                haloA.color = new Color(color.r, color.g, color.b, (0.48f + 0.1f * lat) * Mathf.Clamp01(entrada * 2f) * (1f - salida));
                haloA.rectTransform.localScale = Vector3.one * (0.5f + entrada * 0.65f + 0.03f * lat);
                haloB.color = new Color(color.r, color.g, color.b, (0.35f + 0.08f * lat) * Mathf.Clamp01(entrada * 2f) * (1f - salida));
                haloB.rectTransform.localScale = Vector3.one * (0.4f + entrada * 0.8f + 0.05f * lat);

                // Anillos que se expanden rápido y desaparecen
                float r1 = Mathf.Clamp01(k / 0.35f);
                float r2 = Mathf.Clamp01((k - 0.05f) / 0.35f);
                float r3 = Mathf.Clamp01((k - 0.10f) / 0.35f);
                ring1.color = new Color(color.r, color.g, color.b, 0.75f * (1f - r1));
                ring2.color = new Color(1f, 1f, 0.9f, 0.9f * (1f - r2));
                ring3.color = new Color(color.r, color.g, color.b, 0.9f * (1f - r3));
                ring1.rectTransform.localScale = Vector3.one * (1f + r1 * 4f);
                ring2.rectTransform.localScale = Vector3.one * (1f + r2 * 3.2f);
                ring3.rectTransform.localScale = Vector3.one * (1f + r3 * 2.5f);

                // Chispitas continuas mientras está en pantalla
                if (Random.value < 0.35f && entrada > 0.5f && salida < 0.3f)
                {
                    float ang = Random.Range(0f, Mathf.PI * 2f);
                    Particula.Crear(raiz, sprEst, new Vector2(Random.Range(-80f,80f), 40f + Random.Range(-60f,60f)),
                        Vector2.one * Random.Range(10f, 22f), colAlt[Random.Range(0,colAlt.Length)],
                        new Vector2(Mathf.Cos(ang)*Random.Range(60f,160f), Mathf.Sin(ang)*Random.Range(60f,160f)),
                        0f, Random.Range(0.4f,0.8f), 0f, 0.15f);
                }

                yield return null;
            }

            Destroy(num.gameObject);
            Destroy(haloA.gameObject);
            Destroy(haloB.gameObject);
            Destroy(ring1.gameObject);
            Destroy(ring2.gameObject);
            Destroy(ring3.gameObject);
        }

        IEnumerator MostrarGrito(Transform padre, string frase, Color colorBorde)
        {
            Sonar("hechizo", 1f);
            var txt = Nivel3UI.Texto(padre, frase, 100, Color.white, new Vector2(0f, 40f), new Vector2(1500f, 180f), TextAnchor.MiddleCenter, false);
            Nivel3UI.Contorno(txt, colorBorde, 5f);

            Color[] arcoiris = {
                new Color(1f, 0.3f, 0.3f),   new Color(1f, 0.65f, 0.2f),
                new Color(1f, 0.95f, 0.2f),   new Color(0.3f, 0.9f, 0.3f),
                new Color(0.2f, 0.5f, 1f),    new Color(0.6f, 0.2f, 0.9f)
            };
            var halos = new Image[arcoiris.Length];
            for (int i = 0; i < halos.Length; i++)
            {
                halos[i] = Nivel3UI.Imagen(padre, "HaloG" + i, FrascoQuebradizo.Disco(), new Vector2(0f, 40f), Vector2.one * (260f + i * 60f), false);
                halos[i].color = new Color(arcoiris[i].r, arcoiris[i].g, arcoiris[i].b, 0f);
            }

            float t = 0f;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                float k = t / 1.2f;
                float entrada = Mathf.Clamp01(k / 0.25f);
                float salida = Mathf.Clamp01((k - 0.78f) / 0.22f);
                float temblor = k > 0.25f && k < 0.78f ? Mathf.Sin(t * 90f) * 5f : 0f;
                txt.rectTransform.localScale = Vector3.one * (Mathf.LerpUnclamped(0.2f, 1f, SmoothRebote(entrada)) * (1f + salida * 0.3f));
                txt.rectTransform.anchoredPosition = new Vector2(temblor, 40f + salida * 120f);
                txt.color = new Color(1f, 1f, 1f, 1f - salida);
                for (int i = 0; i < halos.Length; i++)
                {
                    Color c = arcoiris[i];
                    halos[i].color = new Color(c.r, c.g, c.b, 0.42f * entrada * (1f - salida));
                    halos[i].rectTransform.localScale = Vector3.one * (0.7f + entrada * 0.4f + Mathf.Sin(t * 8f + i) * 0.05f);
                }
                yield return null;
            }

            Destroy(txt.gameObject);
            for (int i = 0; i < halos.Length; i++)
                Destroy(halos[i].gameObject);
        }

        static float SmoothRebote(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.7f
                ? Mathf.SmoothStep(0f, 1.08f, t / 0.7f)
                : Mathf.SmoothStep(1.08f, 1f, (t - 0.7f) / 0.3f);
        }
    }
}
