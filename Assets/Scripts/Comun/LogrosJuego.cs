using UnityEngine;

namespace FluxLab
{
    // Define en qué taller se obtiene cada poder, qué hace y con cuántas cargas empieza.
    public static class LogrosJuego
    {
        public enum Poder
        {
            Mirada,
            Lento,
            Pista,
            Deshacer,
            Escudo
        }

        public struct Definicion
        {
            public Poder poder;
            public string nombre;
            public string premio;
            public string como;
            public string recompensa;
            public int nivelMinimo;
            public int cargasIniciales;
        }

        public static readonly Definicion[] Todos =
        {
            new Definicion
            {
                poder = Poder.Mirada,
                nombre = "Primera chispa",
                premio = "Otra mirada: la receta vuelve a mostrarse un momento.",
                como = "Completa el nivel 1.",
                recompensa = "Vistazo x2",
                nivelMinimo = 2,
                cargasIniciales = 2
            },
            new Definicion
            {
                poder = Poder.Lento,
                nombre = "Paciencia",
                premio = "Tiempo lento: la receta se queda más tiempo en el pergamino.",
                como = "Completa el nivel 1.",
                recompensa = "Tiempo lento",
                nivelMinimo = 2,
                cargasIniciales = 1
            },
            new Definicion
            {
                poder = Poder.Pista,
                nombre = "Ojo de búho",
                premio = "Pista: revela cuál es el siguiente ingrediente.",
                como = "Completa el nivel 2.",
                recompensa = "Pista",
                nivelMinimo = 3,
                cargasIniciales = 1
            },
            new Definicion
            {
                poder = Poder.Deshacer,
                nombre = "Mano firme",
                premio = "Deshacer: quita el último ingrediente que echaste.",
                como = "Completa el nivel 3.",
                recompensa = "Deshacer",
                nivelMinimo = 4,
                cargasIniciales = 1
            },
            new Definicion
            {
                poder = Poder.Escudo,
                nombre = "Escudo del caldero",
                premio = "Escudo: el primer error de la mezcla no cuenta.",
                como = "Completa el nivel 4.",
                recompensa = "Escudo",
                nivelMinimo = 5,
                cargasIniciales = 1
            }
        };

        /// <summary>
        /// Indica si el nivel más alto alcanzado cumple el requisito del poder.
        /// </summary>
        public static bool Desbloqueado(Poder poder)
        {
            return AjustesJuego.NivelAlcanzado >= Todos[(int)poder].nivelMinimo;
        }

        // Cada bit representa un poder abierto. Comparar dos máscaras detecta los premios nuevos.
        public static int Mascara()
        {
            int bits = 0;
            for (int i = 0; i < Todos.Length; i++)
            {
                if (Desbloqueado(Todos[i].poder))
                    bits |= 1 << i;
            }

            return bits;
        }

        /// <summary>
        /// Compara los poderes abiertos antes y después del nivel y devuelve los nombres de las recompensas nuevas.
        /// </summary>
        public static string NombresNuevos(int antes, int despues)
        {
            string texto = "";
            for (int i = 0; i < Todos.Length; i++)
            {
                int bit = 1 << i;
                if ((antes & bit) != 0 || (despues & bit) == 0)
                    continue;
                if (texto.Length > 0)
                    texto += " y ";
                texto += Todos[i].recompensa;
            }

            return texto;
        }

        // El valor inicial se deduce del progreso, también para partidas guardadas antes
        // de este cambio. Una vez gastado, el saldo guardado (incluido cero) prevalece.
        public sealed class Inventario
        {
            // Las cargas de práctica viven en memoria. Las cargas ganadas se guardan entre sesiones.
            readonly int[] practica;

            public Inventario(bool esPractica)
            {
                if (esPractica)
                    practica = new[] { 2, 1, 1, 1, 1 };
            }

            public bool Disponible(Poder poder) => practica != null || Desbloqueado(poder);

            /// <summary>
            /// Consulta el saldo de práctica o el saldo guardado. Un poder bloqueado tiene cero cargas.
            /// </summary>
            public int Cargas(Poder poder)
            {
                int indice = (int)poder;
                if (practica != null)
                    return practica[indice];

                return Desbloqueado(poder)
                    ? PlayerPrefs.GetInt(Clave(poder), Todos[indice].cargasIniciales)
                    : 0;
            }

            /// <summary>
            /// Descuenta una carga si hay saldo. Guarda el resultado cuando la carga pertenece al inventario de progreso.
            /// </summary>
            public bool Gastar(Poder poder)
            {
                int restantes = Cargas(poder);
                if (restantes <= 0)
                    return false;

                if (practica != null)
                {
                    practica[(int)poder] = restantes - 1;
                }
                else
                {
                    PlayerPrefs.SetInt(Clave(poder), restantes - 1);
                    PlayerPrefs.Save();
                }

                return true;
            }

            static string Clave(Poder poder) => "flux.inventario." + poder;
        }
    }
}
