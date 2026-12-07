using UnityEngine;

namespace FluxLab
{
    // Centraliza preferencias, apariencia y progreso local mediante PlayerPrefs.
    public static class AjustesJuego
    {
        const string MusicaKey = "flux.musica";
        const string EfectosKey = "flux.efectos";
        const string VolumenGeneralKey = "flux.volumen.general";
        const string VolumenMusicaKey = "flux.volumen.musica";
        const string VolumenEfectosKey = "flux.volumen.efectos";
        const string PantallaCompletaKey = "flux.pantallaCompleta";
        const string ReducirImpactosKey = "flux.reducirImpactos";

        public static float VolumenGeneral
        {
            get => LeerVolumen(VolumenGeneralKey);
            set
            {
                GuardarVolumen(VolumenGeneralKey, value);
                AudioListener.volume = VolumenGeneral;
            }
        }

        public static float VolumenMusica
        {
            get => LeerVolumen(VolumenMusicaKey);
            set => GuardarVolumen(VolumenMusicaKey, value);
        }

        public static float VolumenEfectos
        {
            get => LeerVolumen(VolumenEfectosKey);
            set => GuardarVolumen(VolumenEfectosKey, value);
        }

        // El interruptor silencia el canal y conserva el volumen elegido en el deslizador.
        public static float NivelMusica => MusicaActiva ? VolumenMusica : 0f;
        public static float NivelEfectos => EfectosActivos ? VolumenEfectos : 0f;

        public static bool PantallaCompleta
        {
            get => PlayerPrefs.GetInt(PantallaCompletaKey, Screen.fullScreen ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(PantallaCompletaKey, value ? 1 : 0);
                PlayerPrefs.Save();
                AplicarPantalla();
            }
        }

        public static bool ReducirImpactos
        {
            get => PlayerPrefs.GetInt(ReducirImpactosKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(ReducirImpactosKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Recupera el volumen general y el modo de pantalla guardados antes de cargar la primera escena.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AplicarPreferencias()
        {
            AudioListener.volume = VolumenGeneral;
            if (PlayerPrefs.HasKey(PantallaCompletaKey))
                AplicarPantalla();
        }

        static void AplicarPantalla()
        {
            if (!Application.isEditor)
                Screen.fullScreenMode = PantallaCompleta ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        static float LeerVolumen(string clave) => Mathf.Clamp01(PlayerPrefs.GetFloat(clave, 1f));

        static void GuardarVolumen(string clave, float valor)
        {
            PlayerPrefs.SetFloat(clave, Mathf.Clamp01(valor));
            PlayerPrefs.Save();
        }

        // Restablece audio y pantalla sin tocar el nivel alcanzado, el puntaje ni la apariencia.
        public static void RestablecerPreferencias()
        {
            VolumenGeneral = VolumenMusica = VolumenEfectos = 1f;
            MusicaActiva = EfectosActivos = true;
            ReducirImpactos = false;
            PantallaCompleta = true;
        }
        const string PuntosKey = "flux.puntos";
        const string PocionesKey = "flux.pociones";
        const string PeloKey = "flux.pelo";
        const string TunicaKey = "flux.tunica";
        const string ColorKey = "flux.color";
        const string AccesorioKey = "flux.accesorio";
        const string EfectoKey = "flux.efecto";
        const string NivelKey = "flux.nivel";
        const string NombreKey = "flux.nombre";
        const string GeneroKey = "flux.genero";

        public static bool MusicaActiva
        {
            get => PlayerPrefs.GetInt(MusicaKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(MusicaKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool EfectosActivos
        {
            get => PlayerPrefs.GetInt(EfectosKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(EfectosKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static int MejorPuntaje => PlayerPrefs.GetInt(PuntosKey, 0);

        public static int PocionesHechas => PlayerPrefs.GetInt(PocionesKey, 0);

        public static int Pelo
        {
            get => PlayerPrefs.GetInt(PeloKey, 0);
            set => PlayerPrefs.SetInt(PeloKey, value);
        }

        public static int Tunica
        {
            get => PlayerPrefs.GetInt(TunicaKey, 0);
            set => PlayerPrefs.SetInt(TunicaKey, value);
        }

        public static int ColorTunica
        {
            get => PlayerPrefs.GetInt(ColorKey, 0);
            set => PlayerPrefs.SetInt(ColorKey, value);
        }

        public static int Accesorio
        {
            get => PlayerPrefs.GetInt(AccesorioKey, 0);
            set => PlayerPrefs.SetInt(AccesorioKey, value);
        }

        public static int Efecto
        {
            get => PlayerPrefs.GetInt(EfectoKey, 0);
            set => PlayerPrefs.SetInt(EfectoKey, value);
        }

        public static int NivelAlcanzado => Mathf.Clamp(PlayerPrefs.GetInt(NivelKey, 1), 1, 5);

        // Indica el taller elegido para esta sesión. NivelAlcanzado guarda hasta dónde se puede entrar.
        public static int NivelSeleccionado = 1;

        public static string NombreAprendiz
        {
            get => PlayerPrefs.GetString(NombreKey, "");
            set
            {
                PlayerPrefs.SetString(NombreKey, value == null ? "" : value.Trim());
                PlayerPrefs.Save();
            }
        }

        public static bool EsAprendiza
        {
            get => PlayerPrefs.GetInt(GeneroKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(GeneroKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool TieneFicha => !string.IsNullOrWhiteSpace(NombreAprendiz);

        public static string NombreParaHablar => TieneFicha ? NombreAprendiz.Trim() : "aprendiz";

        public static string Rol => EsAprendiza ? "aprendiza" : "aprendiz";

        public static string Companero => EsAprendiza ? "compañera" : "compañero";

        public static string Articulo => EsAprendiza ? "la" : "el";

        /// <summary>
        /// Limita el taller seleccionado al rango de niveles desbloqueados.
        /// </summary>
        public static void ElegirNivel(int nivel)
        {
            NivelSeleccionado = Mathf.Clamp(nivel, 1, NivelAlcanzado);
        }

        /// <summary>
        /// Desbloquea el taller siguiente y guarda el cambio localmente. El avance termina en el nivel 5.
        /// </summary>
        public static void AvanzarNivel()
        {
            if (NivelAlcanzado >= 5)
                return;
            PlayerPrefs.SetInt(NivelKey, NivelAlcanzado + 1);
            PlayerPrefs.Save();
        }

        public static void GuardarApariencia()
        {
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Conserva el mejor puntaje y suma las pociones acertadas al total acumulado.
        /// </summary>
        public static void RegistrarPuntaje(int puntos, int aciertos)
        {
            if (puntos > MejorPuntaje)
                PlayerPrefs.SetInt(PuntosKey, puntos);
            PlayerPrefs.SetInt(PocionesKey, PocionesHechas + Mathf.Max(0, aciertos));
            PlayerPrefs.Save();
        }
    }
}
