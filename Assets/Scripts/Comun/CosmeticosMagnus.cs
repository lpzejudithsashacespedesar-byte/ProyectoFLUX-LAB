using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FluxLab
{
    // Equipa los accesorios y los efectos que el jugador eligió para el modelo 3D de Magnus.
    public sealed class CosmeticosMagnus : MonoBehaviour
    {
        readonly List<Material> materiales = new List<Material>();
        Mesh mallaCapa;
        Mesh mallaEstrella;
        GameObject accesorioActual;
        GameObject efectoActual;
        Transform[] motas;
        Transform anclaPecho;
        Transform anclaCintura;
        int accesorio = -1;
        int efecto = -1;

        public static CosmeticosMagnus Para(SkinnedMeshRenderer cuerpo)
        {
            if (cuerpo == null)
                return null;

            var animador = cuerpo.GetComponentInParent<Animator>();
            if (animador == null || !animador.isHuman)
                return null;

            if (animador.TryGetComponent(out CosmeticosMagnus existentes))
                return existentes;

            var cosmeticos = animador.gameObject.AddComponent<CosmeticosMagnus>();
            // Las piezas siguen el esqueleto durante el giro y las animaciones.
            var pecho = animador.GetBoneTransform(HumanBodyBones.UpperChest)
                ?? animador.GetBoneTransform(HumanBodyBones.Chest) ?? animador.transform;
            var cintura = animador.GetBoneTransform(HumanBodyBones.Hips) ?? animador.transform;
            cosmeticos.anclaPecho = cosmeticos.CrearAncla("Accesorios de Magnus", pecho, cuerpo.gameObject.layer);
            cosmeticos.anclaCintura = cosmeticos.CrearAncla("Efectos de Magnus", cintura, cuerpo.gameObject.layer);
            cosmeticos.anclaPecho.rotation = animador.transform.rotation;
            cosmeticos.anclaCintura.rotation = animador.transform.rotation;
            return cosmeticos;
        }

        public static void AplicarGuardados(SkinnedMeshRenderer cuerpo)
        {
            Para(cuerpo)?.Aplicar(AjustesJuego.Accesorio, AjustesJuego.Efecto);
        }

        Transform CrearAncla(string nombre, Transform hueso, int capa)
        {
            var objeto = new GameObject(nombre) { layer = capa };
            objeto.transform.SetParent(hueso, false);
            return objeto.transform;
        }

        // Solo reconstruye los objetos cuando cambia la pieza o el efecto seleccionado.
        public void Aplicar(int pieza, int magia)
        {
            pieza = pieza >= 0 && pieza <= 5 ? pieza : 0;
            magia = magia >= 0 && magia <= 5 ? magia : 0;
            if (accesorio != pieza)
            {
                accesorio = pieza;
                Quitar(accesorioActual);
                accesorioActual = pieza > 0 ? CrearAccesorio(pieza) : null;
            }

            if (efecto != magia)
            {
                efecto = magia;
                Quitar(efectoActual);
                motas = null;
                efectoActual = magia > 0 ? CrearEfecto(magia) : null;
            }
        }

        static void Quitar(GameObject objeto)
        {
            if (objeto == null)
                return;
            objeto.SetActive(false);
            Destroy(objeto);
        }

        GameObject CrearAccesorio(int pieza)
        {
            var raiz = CrearAncla("Pieza equipada", anclaPecho, anclaPecho.gameObject.layer);
            Material oro = MaterialDe("#dcb060");
            switch (pieza)
            {
                case 1:
                    raiz.localPosition = new Vector3(0.028f, -0.069f, 0.139f);
                    raiz.localRotation = Quaternion.Euler(0f, 0f, -14f);
                    Forma(raiz, PrimitiveType.Sphere, new Vector3(0f, -0.029f, 0f), new Vector3(0.085f, 0.092f, 0.057f), MaterialDe("#792fbd"));
                    Forma(raiz, PrimitiveType.Cylinder, new Vector3(0f, 0.022f, 0f), new Vector3(0.033f, 0.017f, 0.033f), oro);
                    break;
                case 2:
                    CrearCapa(raiz);
                    Forma(raiz, PrimitiveType.Sphere, new Vector3(0f, 0.035f, 0.091f), new Vector3(0.039f, 0.037f, 0.019f), oro);
                    break;
                case 3:
                    CrearJoya(raiz, new Vector3(0f, -0.035f, 0.096f), 0.072f, PrimitiveType.Sphere, oro, MaterialDe("#ae294d"));
                    break;
                case 4:
                    CrearJoya(raiz, new Vector3(0.067f, 0.031f, 0.091f), 0.062f, PrimitiveType.Sphere, oro, MaterialDe("#477bba"));
                    for (int i = 0; i < 5; i++)
                    {
                        float angulo = (48f + 38f * i) * Mathf.Deg2Rad;
                        Forma(raiz, PrimitiveType.Sphere, new Vector3(0.067f + 0.019f * Mathf.Cos(angulo),
                            0.031f + 0.019f * Mathf.Sin(angulo), 0.117f), Vector3.one * 0.017f, oro);
                    }
                    break;
                case 5:
                    CrearJoya(raiz, new Vector3(0f, -0.058f, 0.098f), 0.085f, PrimitiveType.Cube, oro, MaterialDe("#32a874", 0.3f));
                    break;
            }

            return raiz.gameObject;
        }

        void CrearJoya(Transform raiz, Vector3 posicion, float ancho, PrimitiveType forma, Material oro, Material gema)
        {
            Forma(raiz, PrimitiveType.Sphere, posicion, new Vector3(ancho, ancho, 0.030f), oro);
            var centro = Forma(raiz, forma, posicion + Vector3.forward * 0.018f,
                new Vector3(ancho * 0.53f, ancho * 0.53f, 0.025f), gema);
            centro.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        void CrearCapa(Transform raiz)
        {
            if (mallaCapa == null)
                mallaCapa = ConstruirCapa();

            raiz.gameObject.AddComponent<MeshFilter>().sharedMesh = mallaCapa;
            raiz.gameObject.AddComponent<MeshRenderer>().sharedMaterial = MaterialDe("#44377d");
        }

        static Mesh ConstruirCapa()
        {
            var vertices = new Vector3[35];
            var triangulos = new int[144];
            for (int fila = 0; fila < 5; fila++)
            {
                float altura = fila / 4f;
                for (int columna = 0; columna < 7; columna++)
                {
                    float lado = columna / 3f - 1f;
                    vertices[fila * 7 + columna] = new Vector3(lado * Mathf.Lerp(0.127f, 0.197f, altura),
                        0.06f - altura * 0.386f, -0.077f - Mathf.Sin(altura * 1.6f) * 0.088f
                        + lado * lado * 0.028f + Mathf.Cos(columna * 1.65f) * 0.012f * altura);
                }
            }

            int paso = 0;
            for (int fila = 0; fila < 4; fila++)
            for (int columna = 0; columna < 6; columna++)
            {
                int i = fila * 7 + columna;
                triangulos[paso++] = i;
                triangulos[paso++] = i + 1;
                triangulos[paso++] = i + 7;
                triangulos[paso++] = i + 1;
                triangulos[paso++] = i + 8;
                triangulos[paso++] = i + 7;
            }

            var malla = new Mesh { name = "Capa de alquimista", vertices = vertices, triangles = triangulos };
            malla.RecalculateNormals();
            malla.RecalculateBounds();
            return malla;
        }

        GameObject CrearEfecto(int magia)
        {
            var raiz = CrearAncla("Magia equipada", anclaCintura, anclaCintura.gameObject.layer);
            string[] colores = { "#ffffff", "#ffc05c", "#ffe689", "#bd87ff", "#5ee8dc", "#ffa14d" };
            Material luz = MaterialDe(colores[magia], 0.85f);
            if (magia == 3 || magia == 4)
            {
                var anillo = raiz.gameObject.AddComponent<LineRenderer>();
                anillo.sharedMaterial = luz;
                anillo.useWorldSpace = false;
                anillo.loop = true;
                anillo.startWidth = anillo.endWidth = magia == 3 ? 0.011f : 0.007f;
                anillo.generateLightingData = true;
                anillo.shadowCastingMode = ShadowCastingMode.Off;
                anillo.positionCount = 48;
                for (int i = 0; i < anillo.positionCount; i++)
                {
                    float angulo = i * Mathf.PI * 2f / anillo.positionCount;
                    anillo.SetPosition(i, new Vector3(Mathf.Cos(angulo) * 0.235f, -0.05f, Mathf.Sin(angulo) * 0.21f));
                }
            }

            motas = new Transform[magia == 1 ? 5 : 8];
            for (int i = 0; i < motas.Length; i++)
            {
                float tamano = magia == 2 ? 0.036f : 0.024f;
                motas[i] = magia == 2 ? CrearEstrella(raiz, luz)
                    : Forma(raiz, magia == 4 ? PrimitiveType.Cube : PrimitiveType.Sphere, Vector3.zero, Vector3.one * tamano, luz);
            }

            return raiz.gameObject;
        }

        Transform CrearEstrella(Transform raiz, Material material)
        {
            if (mallaEstrella == null)
            {
                var vertices = new Vector3[11];
                var triangulos = new int[30];
                for (int i = 0; i < 10; i++)
                {
                    float angulo = Mathf.PI * 0.5f + i * Mathf.PI * 0.2f;
                    float radio = i % 2 == 0 ? 0.026f : 0.011f;
                    vertices[i + 1] = new Vector3(Mathf.Cos(angulo) * radio, Mathf.Sin(angulo) * radio, 0f);
                    triangulos[i * 3 + 1] = i + 1;
                    triangulos[i * 3 + 2] = (i + 1) % 10 + 1;
                }
                mallaEstrella = new Mesh { name = "Estrella", vertices = vertices, triangles = triangulos };
                mallaEstrella.RecalculateNormals();
                mallaEstrella.RecalculateBounds();
            }

            Transform estrella = CrearAncla("Estrella", raiz, raiz.gameObject.layer);
            estrella.gameObject.AddComponent<MeshFilter>().sharedMesh = mallaEstrella;
            var renderer = estrella.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return estrella;
        }

        // Actualiza la órbita y la altura de las partículas después del movimiento del personaje.
        void LateUpdate()
        {
            if (motas == null)
                return;

            for (int i = 0; i < motas.Length; i++)
            {
                float vuelta = i * Mathf.PI * 2f / motas.Length;
                float angulo = vuelta + Time.time * (efecto == 4 ? -1.5f : 1.15f);
                float altura = efecto == 5
                    ? Mathf.Repeat(i / (float)motas.Length + Time.time * 0.48f, 1f) * 0.67f - 0.27f
                    : 0.11f + Mathf.Sin(vuelta * 2f + Time.time * 2f) * (efecto == 2 ? 0.24f : 0.13f);
                motas[i].localPosition = new Vector3(Mathf.Cos(angulo) * 0.26f, altura, Mathf.Sin(angulo) * 0.22f);
                motas[i].localRotation = Quaternion.Euler(35f, 0f, angulo * Mathf.Rad2Deg);
            }
        }

        Transform Forma(Transform padre, PrimitiveType forma, Vector3 posicion, Vector3 escala, Material material)
        {
            var pieza = GameObject.CreatePrimitive(forma);
            pieza.layer = padre.gameObject.layer;
            pieza.transform.SetParent(padre, false);
            pieza.transform.localPosition = posicion;
            pieza.transform.localScale = escala;
            pieza.GetComponent<Collider>().enabled = false;
            var renderer = pieza.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return pieza.transform;
        }

        Material MaterialDe(string color, float brillo = 0f)
        {
            Color tinte = Nivel3UI.Hex(color);
            foreach (var previo in materiales)
                if (previo.color == tinte && Mathf.Approximately(previo.GetFloat("_Glow"), brillo))
                    return previo;

            var material = new Material(Resources.Load<Shader>("FluxLab/CosmeticosMagnus")) { color = tinte };
            material.SetFloat("_Glow", brillo);
            materiales.Add(material);
            return material;
        }

        // Libera los materiales y las mallas generados para este personaje.
        void OnDestroy()
        {
            foreach (var material in materiales)
                Destroy(material);
            Destroy(mallaCapa);
            Destroy(mallaEstrella);
        }
    }
}
