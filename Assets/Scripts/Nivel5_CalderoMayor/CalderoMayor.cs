using FluxLab.Nivel2;
using UnityEngine;

namespace FluxLab.Nivel5
{
    [DefaultExecutionOrder(-1000)]
    public class CalderoMayor : MonoBehaviour
    {
        void Awake()
        {
            FondoFrascos.Registrar(FondoNivel5.Nivel, FondoNivel5.Datos);
        }
    }
}