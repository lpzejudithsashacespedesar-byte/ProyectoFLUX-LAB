using UnityEngine;
using UnityEngine.UI;

namespace FluxLab
{
    internal static class BandejaIngredientes
    {
        // Límites horizontales de las seis tablas y franja visible del arte de 2172 × 724.
        // Se normalizan al tamaño importado porque Unity puede reducir la textura.
        static readonly float[] BordesTabla = { 17f, 415f, 755f, 1099f, 1449f, 1775f, 2152f };
        static readonly Vector2 CentroBandeja = new Vector2(-90f, -440f);
        public static readonly Vector2 TamanoCarta = new Vector2(214f, 166f);
        const float SeparacionCarta = 220f;
        public const float AlturaGema = 14f;

        // Qué tabla de color le toca a cada ingrediente (rojo, azul, amarillo, verde, morado, naranja).
        static int ColorDeTabla(IngredientKind tipo)
        {
            switch (tipo)
            {
                case IngredientKind.Fuego: return 0;
                case IngredientKind.Gota: return 1;
                case IngredientKind.Polvo: return 2;
                case IngredientKind.Hierba: return 3;
                case IngredientKind.Cristal: return 4;
                default: return 5;
            }
        }

        // Las cartas comparten estos puestos al colocarlas y al intercambiar su orden.
        public static Vector2 Posicion(int puesto, int cantidad)
        {
            float centro = (cantidad - 1) * 0.5f;
            return CentroBandeja + Vector2.right * ((puesto - centro) * SeparacionCarta);
        }

        static Rect RecorteTabla(Sprite arte, int indice)
        {
            Rect zona = arte.rect;
            float escalaX = zona.width / 2172f;
            float escalaY = zona.height / 724f;
            float izquierda = BordesTabla[indice];
            float ancho = BordesTabla[indice + 1] - izquierda;
            return new Rect(
                (zona.x + izquierda * escalaX) / arte.texture.width,
                (zona.y + 198f * escalaY) / arte.texture.height,
                ancho * escalaX / arte.texture.width,
                388f * escalaY / arte.texture.height);
        }

        public static RectTransform CrearCarta(Transform padre, IngredientKind tipo, Vector2 posicion,
            Sprite arte, Sprite alternativa, out Graphic marco)
        {
            var carta = Nivel3UI.Imagen(padre, "Carta_" + tipo, arte == null ? alternativa : null, posicion, TamanoCarta);
            carta.raycastTarget = arte == null;
            marco = carta;
            if (arte == null)
            {
                if (alternativa != null && alternativa.border.sqrMagnitude > 0f)
                    carta.type = Image.Type.Sliced;
                return carta.rectTransform;
            }

            carta.color = Color.clear;
            var fondo = new GameObject("Marco", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            fondo.transform.SetParent(carta.transform, false);
            var tabla = fondo.GetComponent<RawImage>();
            Nivel3UI.Estirar(tabla.rectTransform);
            tabla.texture = arte.texture;
            tabla.uvRect = RecorteTabla(arte, ColorDeTabla(tipo));
            tabla.raycastTarget = true;
            marco = tabla;
            return carta.rectTransform;
        }
    }
}
