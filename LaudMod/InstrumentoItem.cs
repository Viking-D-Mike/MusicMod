using BepInEx.Configuration;
using UnityEngine;

namespace LaudMod
{
    // Lo comun a los tres instrumentos: con la tecla de usar (R) entras y sales del "modo tocar",
    // y el instrumento se mueve suavemente entre la posicion "en la mano" y la de "tocar".
    // Cada instrumento decide que hacen sus teclas de nota (LeerTeclas).
    public abstract class InstrumentoItem : ShipItem
    {
        private const float velocidadCambio = 4f;

        protected AudioSource fuente;
        protected bool tocando;
        private bool pulsadoEsteFotograma;
        private bool pulsadoAntes;
        private bool botonLiberado = true;
        private float mezcla; // 0 = en la mano, 1 = en posicion de tocar
        private Component colgable; // componente de HooksHangMore, si esta instalado

        public abstract Instrumento Datos { get; }

        public override void OnLoad()
        {
            fuente = GetComponent<AudioSource>();
            Debug.Log(GetType().Name + " cargado. AudioSource encontrado: " + (fuente != null));
        }

        public override void OnBuy()
        {
            // Al comprarlo la tecla de usar sigue pulsada: esperamos a que se suelte
            botonLiberado = false;
        }

        // Si es falso, la tecla de usar hace lo normal del juego (por ejemplo girar el objeto en la mano)
        protected virtual bool UsaTeclaUsar { get { return true; } }

        // El juego llama a esto en cada fotograma mientras mantienes la tecla de usar
        public override void OnAltHeld()
        {
            if (!UsaTeclaUsar)
            {
                base.OnAltHeld();
                return;
            }
            pulsadoEsteFotograma = true;
        }

        public override void ExtraLateUpdate()
        {
            Instrumento d = Datos;
            if (d == null)
            {
                return;
            }

            bool pulsaAhora = pulsadoEsteFotograma;
            pulsadoEsteFotograma = false;
            bool recienPulsado = pulsaAhora && !pulsadoAntes;
            pulsadoAntes = pulsaAhora;
            if (!pulsaAhora)
            {
                botonLiberado = true;
            }

            // Si HooksHangMore esta instalado, la posicion de colgado se actualiza con los ajustes (menu F1)
            if (d.Colgable && LaudPlugin.TipoAttachable != null && LaudPlugin.PropPosicionColgado != null && LaudPlugin.PropGiroColgado != null)
            {
                if (colgable == null)
                {
                    colgable = GetComponent(LaudPlugin.TipoAttachable);
                }
                if (colgable != null)
                {
                    LaudPlugin.PropPosicionColgado.SetValue(colgable, new Vector3(d.ColgPosX.Value, d.ColgPosY.Value, d.ColgPosZ.Value), null);
                    LaudPlugin.PropGiroColgado.SetValue(colgable, new Vector3(d.ColgRotX.Value, d.ColgRotY.Value, d.ColgRotZ.Value), null);
                }
            }

            // Si no esta en la mano, se sale del modo tocar y todo vuelve a su sitio
            if (held == null)
            {
                tocando = false;
                mezcla = 0f;
                holdDistance = d.ManoDistancia.Value;
                holdHeight = d.ManoAltura.Value;
                heldRotationOffset = 0f;
                LeerTeclas(false);
                return;
            }

            if (recienPulsado && sold && botonLiberado)
            {
                tocando = !tocando;
                Debug.Log(GetType().Name + ": modo tocar " + (tocando ? "activado" : "desactivado"));
            }

            LeerTeclas(tocando);

            mezcla = Mathf.MoveTowards(mezcla, tocando ? 1f : 0f, Time.deltaTime * velocidadCambio);
            float suave = mezcla * mezcla * (3f - 2f * mezcla);

            holdDistance = Mathf.Lerp(d.ManoDistancia.Value, d.TocarDistancia.Value, suave);
            holdHeight = Mathf.Lerp(d.ManoAltura.Value, d.TocarAltura.Value, suave);

            Vector3 giroReposo = new Vector3(d.ReposoGiroX.Value, d.ReposoGiroY.Value, d.ReposoGiroZ.Value);
            Vector3 giroTocar = new Vector3(d.TocarGiroX.Value, d.TocarGiroY.Value, d.TocarGiroZ.Value);
            Vector3 giro = Vector3.Lerp(giroReposo, giroTocar, suave);
            if (giro.sqrMagnitude > 0.0001f)
            {
                transform.Rotate(giro, Space.Self);
            }

            Camera camara = Camera.main;
            if (camara != null && suave > 0.001f)
            {
                transform.position += camara.transform.right * d.TocarLateral.Value * suave;
            }
        }

        // Por defecto: cada pulsacion suena una vez (laud y nacaires)
        protected virtual void LeerTeclas(bool activo)
        {
            if (!activo)
            {
                return;
            }
            Instrumento d = Datos;
            for (int i = 0; i < d.Teclas.Length; i++)
            {
                if (d.Teclas[i] != null && Input.GetKeyDown(d.Teclas[i].Value))
                {
                    Golpe(i);
                }
            }
        }

        // Octava: manteniendo la tecla de subir suena el doble de agudo; con la de bajar, la mitad
        protected float FactorOctava()
        {
            if (Datos == LaudPlugin.Nacaires || Datos.SinOctava) return 1f;   // los tambores y la trompeta no cambian de octava
            ConfigEntry<KeyCode> arriba = LaudPlugin.TeclaOctavaArriba, abajo = LaudPlugin.TeclaOctavaAbajo;
            if (arriba != null && arriba.Value != KeyCode.None && Input.GetKey(arriba.Value)) return 2f;
            if (abajo != null && abajo.Value != KeyCode.None && Input.GetKey(abajo.Value)) return Datos.SinOctavaGrave ? 1f : 0.5f;
            return 1f;
        }

        protected void Golpe(int nota)
        {
            Instrumento d = Datos;
            if (d.Clips == null || nota >= d.Clips.Length || d.Clips[nota] == null)
            {
                return;
            }
            if (fuente == null)
            {
                fuente = GetComponent<AudioSource>();
            }
            if (fuente == null)
            {
                return;
            }
            // Fuerza de cada golpe: a veces suave (sonido mas apagado y flojo), a veces fuerte
            AudioClip clip = d.Clips[nota];
            float fuerza;
            if (d.ClipsSuaves != null && nota < d.ClipsSuaves.Length && d.ClipsSuaves[nota] != null && Random.value < 0.45f)
            {
                clip = d.ClipsSuaves[nota];
                fuerza = Random.Range(0.6f, 0.85f);
            }
            else
            {
                fuerza = Random.Range(0.8f, 1f);
            }
            float octava = FactorOctava();
            if (d.Desvios != null || octava != 1f)
            {
                // Cada nota por su propia "voz", para poder cambiarle el tono sin tocar las que siguen sonando
                AudioSource voz = VozLibre();
                float semitonos = d.Desvios != null && nota < d.Desvios.Length ? d.Desvios[nota] : 0f;
                voz.pitch = Mathf.Pow(2f, semitonos / 12f) * octava;
                voz.PlayOneShot(clip, d.Volumen.Value * fuerza);
                return;
            }
            fuente.PlayOneShot(clip, d.Volumen.Value * fuerza);
        }

        private AudioSource[] voces;
        private int siguienteVoz;

        // Varias fuentes de sonido que se turnan (para el piano)
        private AudioSource VozLibre()
        {
            if (voces == null || voces[0] == null)
            {
                voces = new AudioSource[16];
                for (int i = 0; i < voces.Length; i++)
                {
                    GameObject go = new GameObject("voz piano " + i);
                    go.transform.SetParent(transform, false);
                    AudioSource s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.loop = false;
                    s.spatialBlend = fuente.spatialBlend;
                    s.rolloffMode = fuente.rolloffMode;
                    s.minDistance = fuente.minDistance;
                    s.maxDistance = fuente.maxDistance;
                    s.outputAudioMixerGroup = fuente.outputAudioMixerGroup;
                    voces[i] = s;
                }
            }
            AudioSource v = voces[siguienteVoz];
            siguienteVoz = (siguienteVoz + 1) % voces.Length;
            return v;
        }
    }

    [DefaultExecutionOrder(1000)]
    public class NacairesItem : InstrumentoItem
    {
        public override Instrumento Datos { get { return LaudPlugin.Nacaires; } }
    }

    // La kalimba: como el laud, cada pulsacion suena una vez
    [DefaultExecutionOrder(1000)]
    public class KalimbaItem : InstrumentoItem
    {
        public override Instrumento Datos { get { return LaudPlugin.Kalimba; } }
    }

    // El shamisen: como el laud, cada pulsacion suena una vez
    [DefaultExecutionOrder(1000)]
    public class ShamisenItem : InstrumentoItem
    {
        public override Instrumento Datos { get { return LaudPlugin.Shamisen; } }
    }

    // Aplica el volumen muestra a muestra en el hilo de audio, interpolando entre el valor
    // anterior y el nuevo. Asi los fundidos son suaves de verdad: si se cambiara el volumen
    // de golpe en cada fotograma, se oirian pequenos chasquidos en cada escalon.
    public class RampaVolumen : MonoBehaviour
    {
        [System.NonSerialized] public volatile float objetivo;
        private volatile float actual;

        public float Actual { get { return actual; } }

        private void OnAudioFilterRead(float[] datos, int canales)
        {
            float fin = objetivo;
            int muestras = canales > 0 ? datos.Length / canales : 0;
            if (muestras <= 0)
            {
                return;
            }
            float g = actual;
            float paso = (fin - g) / muestras;
            for (int m = 0; m < muestras; m++)
            {
                g += paso;
                int baseIndice = m * canales;
                for (int c = 0; c < canales; c++)
                {
                    datos[baseIndice + c] *= g;
                }
            }
            actual = fin;
        }

        // Crea una "voz": un objeto hijo con su propia fuente de sonido y su rampa de volumen
        public static AudioSource CrearVoz(GameObject padre, AudioSource modelo, string nombre, out RampaVolumen rampa)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre.transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.volume = 1f;
            if (modelo != null)
            {
                s.spatialBlend = modelo.spatialBlend;
                s.rolloffMode = modelo.rolloffMode;
                s.minDistance = modelo.minDistance;
                s.maxDistance = modelo.maxDistance;
                s.outputAudioMixerGroup = modelo.outputAudioMixerGroup;
            }
            rampa = go.AddComponent<RampaVolumen>();
            rampa.objetivo = 0f;
            return s;
        }
    }

    // La flauta suena mientras mantienes la tecla, y se apaga suavemente al soltarla.
    // Usa varias fuentes de sonido: cada nota nueva entra por una que este en silencio,
    // mientras la anterior se apaga (fundido cruzado), con un pequeno deslizamiento de tono.
    // Asi, aunque cambies de nota muy deprisa, nunca se corta en seco un sonido (no hay chasquidos).
    [DefaultExecutionOrder(1000)]
    public class FlautaItem : InstrumentoItem
    {
        private const int numFuentes = 6;
        private const float subida = 12f;          // entra desde el silencio en ~0,08 s
        private const float bajada = 7f;           // se apaga al soltar en ~0,15 s
        private const float cruce = 16f;           // la nota nueva entra en ~0,06 s
        private const float salida = 6f;           // la nota anterior se apaga en ~0,17 s (se solapan, sin corte)
        private const float tiempoDeslizar = 0.06f;
        // Semitonos de cada nota respecto a la primera (escala mayor: flauta 8 notas, zanfona 10)
        private static readonly int[] semitonos = { 0, 2, 4, 5, 7, 9, 11, 12, 14, 16 };

        private AudioSource[] fuentes;
        private RampaVolumen[] rampas;
        private readonly float[] vols = new float[numFuentes];
        private int activa;
        private int notaActual = -1;
        private int notaSonando = -1;
        private float deslizar = tiempoDeslizar;
        private float tonoInicio = 1f;
        private float octavaSonando = 1f;   // octava de la nota que suena (1 normal, 2 aguda, 0,5 grave)
        private float tonoOctava = 1f;      // cuanto se acelera la grabacion (1 si hay grabacion aguda de verdad)

        public override Instrumento Datos { get { return LaudPlugin.Flauta; } }

        private bool PrepararFuentes()
        {
            if (fuentes != null && fuentes[0] != null)
            {
                return true;
            }
            AudioSource modelo = GetComponent<AudioSource>();
            if (modelo == null)
            {
                return false;
            }
            fuentes = new AudioSource[numFuentes];
            rampas = new RampaVolumen[numFuentes];
            for (int i = 0; i < numFuentes; i++)
            {
                fuentes[i] = RampaVolumen.CrearVoz(gameObject, modelo, "voz " + i, out rampas[i]);
            }
            return true;
        }

        // La fuente mas silenciosa (que no sea la activa) para la nota nueva
        private int FuenteLibre()
        {
            int mejor = -1;
            float menor = float.MaxValue;
            for (int i = 0; i < numFuentes; i++)
            {
                if (i == activa && vols[i] > 0.001f)
                {
                    continue;
                }
                if (vols[i] < menor)
                {
                    menor = vols[i];
                    mejor = i;
                }
            }
            return mejor < 0 ? activa : mejor;
        }

        protected override void LeerTeclas(bool activo)
        {
            if (!PrepararFuentes())
            {
                return;
            }
            Instrumento d = Datos;
            int n = d.Teclas.Length;

            if (activo)
            {
                // La ultima tecla pulsada manda
                for (int i = 0; i < n; i++)
                {
                    if (d.Teclas[i] != null && Input.GetKeyDown(d.Teclas[i].Value))
                    {
                        notaActual = i;
                    }
                }
                // Si sueltas la que sonaba pero mantienes otra, pasa a esa
                if (notaActual >= 0 && !Input.GetKey(d.Teclas[notaActual].Value))
                {
                    notaActual = -1;
                    for (int i = n - 1; i >= 0; i--)
                    {
                        if (d.Teclas[i] != null && Input.GetKey(d.Teclas[i].Value))
                        {
                            notaActual = i;
                            break;
                        }
                    }
                }
            }
            else
            {
                notaActual = -1;
            }

            bool hayNota = notaActual >= 0 && notaActual < d.Clips.Length && d.Clips[notaActual] != null;
            float octava = activo ? FactorOctava() : octavaSonando;

            // Nota nueva (o la misma en otra octava): entra por una fuente en silencio
            if (hayNota && (notaActual != notaSonando || octava != octavaSonando))
            {
                int anterior = notaSonando;
                activa = FuenteLibre();
                AudioSource nueva = fuentes[activa];
                // Octava aguda con grabacion propia (chelo): se usa tal cual, sin acelerar
                AudioClip clipNota = d.Clips[notaActual];
                float tono = octava;
                if (octava == 2f && d.ClipsAltos != null && notaActual < d.ClipsAltos.Length && d.ClipsAltos[notaActual] != null)
                {
                    clipNota = d.ClipsAltos[notaActual];
                    tono = 1f;
                }
                bool conPrincipio = d.LargoBucle > 0f;   // trompeta: cada nota empieza con su golpe de aire
                if (nueva.clip != clipNota || !nueva.isPlaying || conPrincipio)
                {
                    nueva.Stop();
                    nueva.clip = clipNota;
                    nueva.loop = !conPrincipio;
                    nueva.timeSamples = 0;
                    vols[activa] = 0f;
                    rampas[activa].objetivo = 0f;
                    nueva.Play();
                }

                if (!d.SinDeslizar && anterior >= 0 && anterior < semitonos.Length && notaActual < semitonos.Length)
                {
                    // Empieza un poco desplazada hacia la nota anterior (como mucho 1,5 semitonos,
                    // para que en los saltos grandes no suene un "silbido") y llega a la suya en 0,06 s
                    float desvio = Mathf.Clamp((semitonos[anterior] - semitonos[notaActual]) * 0.5f, -1.5f, 1.5f);
                    tonoInicio = Mathf.Pow(2f, desvio / 12f);
                    deslizar = 0f;
                }
                else
                {
                    tonoInicio = 1f;
                    deslizar = tiempoDeslizar;
                }
                octavaSonando = octava;
                tonoOctava = tono;
                nueva.pitch = tonoInicio * tonoOctava;
                notaSonando = notaActual;
            }
            if (!hayNota)
            {
                notaSonando = -1;
            }

            // Principio + bucle (trompeta): al llegar al final del bucle vuelve a su inicio, sin repetir el principio
            if (d.LargoBucle > 0f)
            {
                for (int i = 0; i < numFuentes; i++)
                {
                    AudioSource s = fuentes[i];
                    if (s == null || s.clip == null || !s.isPlaying) continue;
                    int hz = s.clip.frequency;
                    int inicio = Mathf.RoundToInt(d.InicioBucle * hz);
                    int largo = Mathf.RoundToInt(d.LargoBucle * hz);
                    if (largo <= 0 || inicio + largo > s.clip.samples) continue;
                    int t = s.timeSamples;
                    if (t >= inicio + largo) s.timeSamples = t - largo;
                }
            }

            // Deslizamiento de tono de la nota que entra
            if (deslizar < tiempoDeslizar)
            {
                deslizar += Time.deltaTime;
                float t = Mathf.Clamp01(deslizar / tiempoDeslizar);
                t = t * t * (3f - 2f * t);
                fuentes[activa].pitch = Mathf.Lerp(tonoInicio, 1f, t) * tonoOctava;
            }
            else
            {
                fuentes[activa].pitch = tonoOctava;
            }

            // Volumen de cada fuente
            float volumenMax = Mathf.Max(d.Volumen.Value, 0.01f);
            bool cruzando = false;
            for (int i = 0; i < numFuentes; i++)
            {
                if (i != activa && vols[i] > 0.001f)
                {
                    cruzando = true;
                }
            }
            for (int i = 0; i < numFuentes; i++)
            {
                bool esActiva = i == activa;
                float objetivo = (esActiva && hayNota) ? d.Volumen.Value : 0f;
                float velocidad;
                if (objetivo > vols[i])
                {
                    velocidad = cruzando ? cruce : subida;
                }
                else
                {
                    velocidad = esActiva ? bajada : salida;
                }
                vols[i] = Mathf.MoveTowards(vols[i], objetivo, Time.deltaTime * velocidad * volumenMax);
                rampas[i].objetivo = vols[i];
                if (vols[i] <= 0.0001f && objetivo <= 0f && rampas[i].Actual <= 0.0001f && fuentes[i].isPlaying)
                {
                    fuentes[i].Stop();
                    fuentes[i].pitch = 1f;
                }
            }
        }
    }

    // El violin: las notas funcionan como la flauta (suenan mientras mantienes la tecla).
    // El arco va y viene: cada nota nueva cambia de sentido, va mas deprisa si tocas rapido
    // y avanza despacio mientras mantienes la nota. Si llega al final, se da la vuelta.
    [DefaultExecutionOrder(1000)]
    public class ViolinItem : FlautaItem
    {
        private Transform arco;
        private bool buscadoArco;
        private Vector3 arcoPos0, arcoEje;
        private float arcoMedio;      // cuanto puede ir hacia cada lado
        private float arcoSitio;      // -1 .. 1
        private float sentido = 1f;
        private float rapidez = 0.5f; // recorridos por segundo
        private float ultimaNota = -10f;

        public override Instrumento Datos { get { return LaudPlugin.Violin; } }

        protected override void LeerTeclas(bool activo)
        {
            base.LeerTeclas(activo);
            if (!buscadoArco)
            {
                buscadoArco = true;
                arco = transform.Find("arco");
                if (arco != null)
                {
                    MeshFilter mf = arco.GetComponent<MeshFilter>();
                    Vector3 e = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.bounds.extents : Vector3.one * 0.3f;
                    Vector3 eje = (e.x >= e.y && e.x >= e.z) ? Vector3.right : (e.y >= e.z ? Vector3.up : Vector3.forward);
                    float largo = Mathf.Max(e.x, Mathf.Max(e.y, e.z));
                    arcoPos0 = arco.localPosition;
                    arcoEje = arco.localRotation * Vector3.Scale(eje, arco.localScale);
                    arcoMedio = largo * 0.6f;
                }
                Debug.Log("VIOLIN: arco encontrado " + (arco != null) + ", recorrido " + arcoMedio.ToString("F3"));
            }
            if (arco == null) return;

            Instrumento d = Datos;
            bool alguna = false;
            bool nueva = false;
            if (activo)
            {
                for (int i = 0; i < d.Teclas.Length; i++)
                {
                    if (d.Teclas[i] == null) continue;
                    if (Input.GetKeyDown(d.Teclas[i].Value)) nueva = true;
                    if (Input.GetKey(d.Teclas[i].Value)) alguna = true;
                }
            }

            if (nueva)
            {
                float hueco = Time.time - ultimaNota;
                ultimaNota = Time.time;
                sentido = -sentido;
                // Notas seguidas y rapidas: el arco va deprisa. Notas largas: va despacio
                rapidez = Mathf.Clamp(0.9f / Mathf.Max(hueco, 0.05f), 0.35f, 3f);
            }

            if (alguna)
            {
                arcoSitio += sentido * rapidez * 2f * Time.deltaTime;
                if (arcoSitio > 1f) { arcoSitio = 1f; sentido = -1f; }
                if (arcoSitio < -1f) { arcoSitio = -1f; sentido = 1f; }
                // Mientras se mantiene, va frenando poco a poco hasta un paso lento
                rapidez = Mathf.MoveTowards(rapidez, 0.35f, Time.deltaTime * 0.8f);
            }
            else if (!activo)
            {
                arcoSitio = Mathf.MoveTowards(arcoSitio, 0f, Time.deltaTime * 2f);
            }
            arco.localPosition = arcoPos0 + arcoEje.normalized * (arcoSitio * arcoMedio);
        }
    }

    // El violonchelo: funciona igual que el violin (mismo arco que va y viene), solo cambian sus datos
    [DefaultExecutionOrder(1000)]
    public class CheloItem : ViolinItem
    {
        public override Instrumento Datos { get { return LaudPlugin.Chelo; } }
    }

    // El tambor de cuerdas: cada tecla es un sitio donde golpear con una baqueta fija (centro y borde con las dos manos,
    // aro con la izquierda, sin bordon con la derecha) y el redoble (las dos). Mayus (subir octava) = fuerte; Alt = suave.
    // Sin tocar, las baquetas se guardan en el portabaquetas del lateral (copias "_guardada" del modelo, ocultas).
    [DefaultExecutionOrder(1000)]
    public class TamborItem : InstrumentoItem
    {
        private const float golpesRedoble = 15f;   // golpes por segundo del redoble
        private const float subidaRedoble = 1.5f;  // segundos hasta el redoble con toda su fuerza
        private const float anguloGolpe = 22f;     // cuanto se levanta la baqueta en un golpe normal

        private static readonly string[] nombres = { "baqueta_derecha", "baqueta_izquierda" };
        // Teclas 1 a 6: sitio y baqueta (0 = derecha, 1 = izquierda). La tecla 7 es el redoble
        private static readonly string[] sitios = { "centro", "centro", "borde", "borde", "aro", "bum" };
        private static readonly int[] manos = { 1, 0, 1, 0, 1, 0 };
        private readonly Transform[] palo = new Transform[2];
        private readonly Vector3[] posTocar = new Vector3[2], posGuardada = new Vector3[2], eje = new Vector3[2];
        private readonly Quaternion[] rotTocar = new Quaternion[2], rotGuardada = new Quaternion[2];
        private readonly float[] alzado = new float[2];
        private System.Collections.Generic.Dictionary<string, AudioClip> sonidos;
        private bool buscadas;
        private float mezclaPalos;
        private float inicioRedoble = -1f, proximoRedoble;
        private int mano;

        public override Instrumento Datos { get { return LaudPlugin.Tambor; } }

        private static Transform Buscar(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform h in t)
            {
                Transform r = Buscar(h, n);
                if (r != null) return r;
            }
            return null;
        }

        // Direccion de la baqueta (del mango a la punta) en el espacio de su padre
        private static Vector3 Direccion(Transform p)
        {
            MeshFilter mf = p.GetComponent<MeshFilter>();
            Vector3 c = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.bounds.center : Vector3.left;
            return (p.localRotation * Vector3.Scale(c, p.localScale)).normalized;
        }

        private void BuscarPalos()
        {
            buscadas = true;
            for (int i = 0; i < 2; i++)
            {
                palo[i] = Buscar(transform, nombres[i]);
                if (palo[i] == null) continue;
                posTocar[i] = palo[i].localPosition;
                rotTocar[i] = palo[i].localRotation;
                posGuardada[i] = posTocar[i];
                rotGuardada[i] = rotTocar[i];
                Vector3 arriba = Vector3.up;
                Transform g = Buscar(transform, nombres[i] + "_guardada");
                if (g != null)
                {
                    Transform padre = palo[i].parent;
                    posGuardada[i] = padre.InverseTransformPoint(g.position);
                    rotGuardada[i] = Quaternion.Inverse(padre.rotation) * g.rotation;
                    // La guardada esta de pie con la punta abajo: su mango apunta hacia arriba del tambor
                    MeshFilter mf = g.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        arriba = -(rotGuardada[i] * Vector3.Scale(mf.sharedMesh.bounds.center, g.localScale)).normalized;
                    }
                    foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                    foreach (Collider c in g.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
                Vector3 e = Vector3.Cross(Direccion(palo[i]), arriba);
                eje[i] = e.sqrMagnitude > 0.0001f ? e.normalized : Vector3.forward;
            }
            Debug.Log("TAMBOR: baquetas encontradas " + (palo[0] != null) + " / " + (palo[1] != null));
        }

        private AudioClip Sonido(string nombre)
        {
            if (sonidos == null)
            {
                sonidos = new System.Collections.Generic.Dictionary<string, AudioClip>();
                Instrumento d = Datos;
                if (d.SonidosExtra != null && d.ClipsExtra != null)
                {
                    for (int i = 0; i < d.SonidosExtra.Length && i < d.ClipsExtra.Length; i++)
                    {
                        if (d.ClipsExtra[i] != null) sonidos[d.SonidosExtra[i]] = d.ClipsExtra[i];
                    }
                }
            }
            AudioClip c;
            return sonidos.TryGetValue(nombre, out c) ? c : null;
        }

        private void Sonar(AudioClip clip, float vol)
        {
            if (clip == null) return;
            if (fuente == null) fuente = GetComponent<AudioSource>();
            if (fuente == null) return;
            fuente.PlayOneShot(clip, Datos.Volumen.Value * vol * Random.Range(0.92f, 1f));
        }

        private bool Pulsada(int i)
        {
            Instrumento d = Datos;
            return i < d.Teclas.Length && d.Teclas[i] != null && Input.GetKeyDown(d.Teclas[i].Value);
        }

        private bool Mantenida(int i)
        {
            Instrumento d = Datos;
            return i < d.Teclas.Length && d.Teclas[i] != null && Input.GetKey(d.Teclas[i].Value);
        }

        // "fuerte" con Mayus, "suave" con Alt, si no "normal"
        private static string Fuerza()
        {
            ConfigEntry<KeyCode> arriba = LaudPlugin.TeclaOctavaArriba, abajo = LaudPlugin.TeclaOctavaAbajo;
            if (arriba != null && arriba.Value != KeyCode.None && Input.GetKey(arriba.Value)) return "fuerte";
            if (abajo != null && abajo.Value != KeyCode.None && Input.GetKey(abajo.Value)) return "suave";
            return "normal";
        }

        // Un golpe con una baqueta (0 = derecha, 1 = izquierda); cada mano tiene su propia toma del sonido
        private void Golpear(string sitio, string fuerza, float vol, int m)
        {
            string toma = m == 0 ? "_a" : "_b";
            AudioClip c = sitio == "aro" ? Sonido("tambor_aro" + toma) : Sonido("tambor_" + sitio + "_" + fuerza + toma);
            float v = vol;
            if (sitio == "aro") v *= fuerza == "fuerte" ? 1.35f : (fuerza == "suave" ? 0.55f : 1f);
            Sonar(c, v);
            alzado[m] = Mathf.Max(alzado[m], fuerza == "fuerte" ? 1.5f : (fuerza == "suave" ? 0.55f : 1f));
        }

        protected override void LeerTeclas(bool activo)
        {
            if (!buscadas) BuscarPalos();
            if (activo)
            {
                string fuerza = Fuerza();
                for (int i = 0; i < sitios.Length; i++)
                {
                    if (Pulsada(i)) Golpear(sitios[i], fuerza, 1f, manos[i]);
                }
                // Redoble: mientras se mantiene, golpes muy seguidos en el centro alternando manos, que van creciendo
                if (Mantenida(6))
                {
                    if (inicioRedoble < 0f) { inicioRedoble = Time.time; proximoRedoble = Time.time; }
                    while (Time.time >= proximoRedoble)
                    {
                        float f = Mathf.Clamp01((Time.time - inicioRedoble) / subidaRedoble);
                        int m = mano; mano = 1 - mano;
                        Golpear("centro", fuerza, 0.75f + 0.25f * f, m);
                        alzado[m] = 0.3f + 0.25f * f;
                        proximoRedoble += 1f / golpesRedoble;
                    }
                }
                else
                {
                    inicioRedoble = -1f;
                }
            }
            else
            {
                inicioRedoble = -1f;
            }

            // Baquetas: en el parche mientras tocas, en el portabaquetas si no
            mezclaPalos = Mathf.MoveTowards(mezclaPalos, activo ? 1f : 0f, Time.deltaTime * 4f);
            float s = mezclaPalos * mezclaPalos * (3f - 2f * mezclaPalos);
            for (int i = 0; i < 2; i++)
            {
                if (palo[i] == null) continue;
                alzado[i] = Mathf.MoveTowards(alzado[i], 0f, Time.deltaTime * 7f);
                Quaternion tocar = Quaternion.AngleAxis(alzado[i] * anguloGolpe, eje[i]) * rotTocar[i];
                palo[i].localPosition = Vector3.Lerp(posGuardada[i], posTocar[i], s);
                palo[i].localRotation = Quaternion.Slerp(rotGuardada[i], tocar, s);
            }
        }
    }

    // La darbuka: se toca con las manos. Cada tecla es un golpe (dum, tek, ka) y la ultima
    // es el redoble (tek y ka alternados muy rapido). Mayus golpea mas fuerte y Alt mas suave
    public class DarbukaItem : InstrumentoItem
    {
        private const float golpesRedoble = 14f;
        private const float subidaRedoble = 1.2f;
        private static readonly string[] golpes = { "dum", "tek", "ka" };
        private System.Collections.Generic.Dictionary<string, AudioClip> sonidos;
        private readonly bool[] toma = new bool[3];
        private float inicioRedoble = -1f, proximoRedoble;
        private bool mano;

        public override Instrumento Datos { get { return LaudPlugin.Darbuka; } }

        private AudioClip Sonido(string nombre)
        {
            if (sonidos == null)
            {
                sonidos = new System.Collections.Generic.Dictionary<string, AudioClip>();
                Instrumento d = Datos;
                if (d.SonidosExtra != null && d.ClipsExtra != null)
                {
                    for (int i = 0; i < d.SonidosExtra.Length && i < d.ClipsExtra.Length; i++)
                    {
                        if (d.ClipsExtra[i] != null) sonidos[d.SonidosExtra[i]] = d.ClipsExtra[i];
                    }
                }
            }
            AudioClip c;
            return sonidos.TryGetValue(nombre, out c) ? c : null;
        }

        private bool Pulsada(int i)
        {
            Instrumento d = Datos;
            return i < d.Teclas.Length && d.Teclas[i] != null && Input.GetKeyDown(d.Teclas[i].Value);
        }

        private bool Mantenida(int i)
        {
            Instrumento d = Datos;
            return i < d.Teclas.Length && d.Teclas[i] != null && Input.GetKey(d.Teclas[i].Value);
        }

        // 2 = fuerte (Mayus), 0 = suave (Alt), 1 = normal
        private static int Fuerza()
        {
            ConfigEntry<KeyCode> arriba = LaudPlugin.TeclaOctavaArriba, abajo = LaudPlugin.TeclaOctavaAbajo;
            if (arriba != null && arriba.Value != KeyCode.None && Input.GetKey(arriba.Value)) return 2;
            if (abajo != null && abajo.Value != KeyCode.None && Input.GetKey(abajo.Value)) return 0;
            return 1;
        }

        // Golpe: "fuerte" usa la toma fuerte a tope, "normal" la toma fuerte mas bajita y "suave" la toma suave
        private void Golpear(int g, int fuerza, float vol, bool tomaB)
        {
            string nombre = "darbuka_" + golpes[g] + (fuerza == 0 ? "_suave" : "_fuerte") + (tomaB ? "_b" : "_a");
            AudioClip c = Sonido(nombre);
            if (c == null) return;
            if (fuente == null) fuente = GetComponent<AudioSource>();
            if (fuente == null) return;
            float v = vol * (fuerza == 1 ? 0.6f : 1f);
            fuente.PlayOneShot(c, Datos.Volumen.Value * v * Random.Range(0.92f, 1f));
        }

        protected override void LeerTeclas(bool activo)
        {
            if (!activo) { inicioRedoble = -1f; return; }
            int fuerza = Fuerza();
            for (int i = 0; i < golpes.Length; i++)
            {
                if (Pulsada(i))
                {
                    Golpear(i, fuerza, 1f, toma[i]);
                    toma[i] = !toma[i];
                }
            }
            // Redoble: mientras se mantiene, tek y ka alternados, que van creciendo
            if (Mantenida(3))
            {
                if (inicioRedoble < 0f) { inicioRedoble = Time.time; proximoRedoble = Time.time; }
                while (Time.time >= proximoRedoble)
                {
                    float f = Mathf.Clamp01((Time.time - inicioRedoble) / subidaRedoble);
                    Golpear(mano ? 2 : 1, fuerza, 0.7f + 0.3f * f, mano);
                    mano = !mano;
                    proximoRedoble += 1f / golpesRedoble;
                }
            }
            else
            {
                inicioRedoble = -1f;
            }
        }
    }

    // La trompeta natural: como la flauta (suena mientras mantienes la tecla), pero cada nota empieza
    // con su golpe de aire, no desliza entre notas y no cambia de octava
    [DefaultExecutionOrder(1000)]
    public class TrompetaItem : FlautaItem
    {
        public override Instrumento Datos { get { return LaudPlugin.Trompeta; } }
    }

    // La zanfona: las notas funcionan como la flauta (suenan mientras mantienes la tecla),
    // y ademas, mientras estas en modo tocar, suena el bordon de fondo y gira la manivela.
    [DefaultExecutionOrder(1000)]
    public class ZanfonaItem : FlautaItem
    {
        private const float velocidadFondo = 2.5f;   // el bordon entra y sale en ~0,4 s
        private const float vueltasPorSegundo = 1.2f;

        private AudioSource fondo;
        private RampaVolumen rampaFondo;
        private float volFondo;
        private Transform manivela;
        private bool buscadaManivela;

        public override Instrumento Datos { get { return LaudPlugin.Zanfona; } }

        protected override void LeerTeclas(bool activo)
        {
            base.LeerTeclas(activo);

            Instrumento d = Datos;
            if (d == null || d.ClipFondo == null)
            {
                return;
            }

            if (fondo == null)
            {
                fondo = RampaVolumen.CrearVoz(gameObject, GetComponent<AudioSource>(), "bordon", out rampaFondo);
                fondo.clip = d.ClipFondo;
            }

            float maximo = d.Volumen.Value * (d.VolumenFondo != null ? d.VolumenFondo.Value : 0.6f);
            float objetivo = activo ? maximo : 0f;
            volFondo = Mathf.MoveTowards(volFondo, objetivo, Time.deltaTime * velocidadFondo * Mathf.Max(maximo, 0.01f));
            rampaFondo.objetivo = volFondo;
            if (volFondo > 0.0001f && !fondo.isPlaying)
            {
                fondo.Play();
            }
            else if (volFondo <= 0.0001f && objetivo <= 0f && rampaFondo.Actual <= 0.0001f && fondo.isPlaying)
            {
                fondo.Stop();
            }

            // La manivela gira mientras suena el bordon (arranca y frena suave con su volumen)
            if (!buscadaManivela)
            {
                manivela = transform.Find("manivela");
                buscadaManivela = true;
            }
            if (manivela != null && maximo > 0.0001f)
            {
                float ritmo = volFondo / maximo;
                manivela.Rotate(Vector3.right, 360f * vueltasPorSegundo * ritmo * Time.deltaTime, Space.Self);
            }
        }
    }
}
