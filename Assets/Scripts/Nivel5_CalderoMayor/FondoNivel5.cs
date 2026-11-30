using FluxLab.Nivel2;
using UnityEngine;

namespace FluxLab.Nivel5
{
    public static class FondoNivel5
    {
        public const int Nivel = 5;
        public const string Ruta = "FluxLab/NIVEL5-IMAGENES/fondo_caldero_mayor";
        public const float Ancho = 1622f;
        public const float Alto = 969f;

        public static readonly FondoFrascos Datos = new FondoFrascos
        {
            nivel = Nivel,
            ruta = Ruta,
            ancho = Ancho,
            alto = Alto,

            // ── Caldero mayor en el centro del círculo rúnico ──
            zonaCaldero = new RectInt(640, 488, 390, 307),
            centroCalderoX = 838f,
            piesCalderoY = 792f,
            siluetaCaldero = new[]
            {
                new Vector4(840f, 520f, 160f, 30f),
                new Vector4(838f, 560f, 157f, 14f),
                new Vector4(838f, 650f, 168f, 90f),
                new Vector4(670f, 578f, 24f, 44f),
                new Vector4(1004f, 578f, 24f, 44f),
                new Vector4(718f, 730f, 18f, 24f),
                new Vector4(958f, 730f, 18f, 24f),
                new Vector4(837f, 752f, 26f, 42f)
            },

            // ── Boca del caldero con líquido verde esmeralda ──
            bocaDibujo = new Vector2(840f, 517f),
            radioBocaDibujo = 142f,
            achatarBoca = 0.16f,
            liquido = new Color(0.35f, 0.85f, 0.35f, 1f),

            // ── Magnus de pie a la izquierda del caldero ──
            piesMagnusDibujo = new Vector2(360f, 810f),
            altoMagnus = 480f,

            bienvenida = "¡Bienvenido al Caldero Mayor!",
            subtitulo = "Nivel 5  ·  La prueba del maestro",
            superaste = "¡Superaste el Caldero Mayor!",
            pocion = "Poción del Maestro",

            fraseConteo = "¡A mezclar, atentooo!",
            numerosDeCristal = false,
            coloresConteo = new[]
            {
                new Color(1f, 0.48f, 0.35f, 1f),
                new Color(1f, 0.82f, 0.35f, 1f),
                new Color(0.5f, 0.88f, 0.42f, 1f)
            },

            pasilloDeFrascos = false,
            construirVida = (capa, escena, config) => capa.gameObject.AddComponent<CalderoMayorVivo>().Construir()
        };

        public static Vector2 ACanvas(float x, float y) => Datos.ACanvas(x, y);

        public static float Escala => Datos.Escala;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Registrar()
        {
            FondoFrascos.Registrar(Nivel, Datos);
        }
    }
}
