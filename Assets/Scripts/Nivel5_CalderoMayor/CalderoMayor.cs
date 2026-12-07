using FluxLab.Nivel2;
using UnityEngine;

namespace FluxLab.Nivel5
{
    // Registra el fondo del nivel 5 antes de que MesaDeFrascos construya la escena.
    [DefaultExecutionOrder(-1000)]
    public class CalderoMayor : MonoBehaviour
    {
        void Awake()
        {
            FondoFrascos.Registrar(FondoNivel5.Nivel, FondoNivel5.Datos);
        }
    }
}