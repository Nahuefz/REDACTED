using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    private ActorDialogo[] actoresActuales;
    private PlayerAlignment playerAlignmentCache;

    [Header("Componentes UI")]
    public GameObject panelDialogo;
    public TextMeshProUGUI textoNombre;
    public TextMeshProUGUI textoDialogo;
    public GameObject iconoContinuar;

    [Header("Nota")]
    public GameObject notaEnCamara;

    [Header("Maquina de Escribir")]
    public bool usarEfectoMaquina = true;
    public float tiempoEntreLetras = 0.045f;

    [Header("Sonidos tipo Animal Crossing")]
    public AudioSource audioSourceVoces;
    [Tooltip("Sonidos por defecto si el NPC no pasa su propia lista.")]
    public AudioClip[] sonidosLetras;
    [Tooltip("Cada cuantas letras suena un blip (2 o 3 suele quedar bien).")]
    public int sonarCadaCuantasLetras = 2;
    [Range(0.5f, 1.5f)] public float pitchMin = 0.9f;
    [Range(0.5f, 1.5f)] public float pitchMax = 1.15f;

    private Queue<LineaDeDialogo> oraciones;
    private Coroutine _rutinaEscritura;
    private string _textoLineaActual;
    private AudioClip[] _sonidosDialogoActual;
    private AudioClip[] _sonidosLineaActual;

    private bool talking = false;
    private bool looking = false;

    public bool EstaEscribiendo { get; private set; }

    [SerializeField] Image interactButtonImage;
    private Inventory _currentInventory;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (audioSourceVoces == null)
        {
            audioSourceVoces = GetComponent<AudioSource>();
            if (audioSourceVoces == null)
            {
                audioSourceVoces = gameObject.AddComponent<AudioSource>();
                audioSourceVoces.playOnAwake = false;
                audioSourceVoces.spatialBlend = 0f; // 2D
            }
        }

        oraciones = new Queue<LineaDeDialogo>();
        if (panelDialogo != null) panelDialogo.SetActive(false);
        if (notaEnCamara != null) notaEnCamara.SetActive(false);
    }

    private void Update()
    {
        if (talking && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            MostrarSiguienteOracion();
        }
    }

    public void EmpezarDialogo(
        DialogoData dialogo,
        Inventory inventory = null,
        ActorDialogo[] actoresEscena = null,
        AudioClip[] sonidosVoz = null)
    {
        _currentInventory = inventory;
        talking = true;
        if (panelDialogo != null) panelDialogo.SetActive(true);
        if (interactButtonImage != null) interactButtonImage.enabled = false;

        actoresActuales = actoresEscena;
        _sonidosDialogoActual = (sonidosVoz != null && sonidosVoz.Length > 0) ? sonidosVoz : sonidosLetras;

        if (playerAlignmentCache == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerAlignmentCache = p.GetComponent<PlayerAlignment>();
        }

        oraciones.Clear();

        foreach (LineaDeDialogo linea in dialogo.dialogos)
        {
            LineaDeDialogo lineaProcesada = linea;

            if (string.IsNullOrWhiteSpace(lineaProcesada.nombrePersonaje))
            {
                lineaProcesada.nombrePersonaje = dialogo.nombrePorDefecto;
            }

            oraciones.Enqueue(lineaProcesada);
        }

        MostrarSiguienteOracion();
    }

    public void MostrarSiguienteOracion()
    {
        // Si todavia se esta escribiendo, completamos la frase al instante
        if (EstaEscribiendo)
        {
            CompletarOracionActual();
            return;
        }

        if (oraciones.Count == 0)
        {
            TerminarDialogo();
            return;
        }

        LineaDeDialogo oracionActual = oraciones.Dequeue();

        if (textoNombre != null) textoNombre.text = oracionActual.nombrePersonaje;

        // Sonidos base para esta linea
        _sonidosLineaActual = _sonidosDialogoActual;

        // Logica de camara y override de voz por actor
        if (actoresActuales != null)
        {
            foreach (ActorDialogo actor in actoresActuales)
            {
                if (actor.nombreEnElScript == oracionActual.nombrePersonaje)
                {
                    if (playerAlignmentCache != null && actor.anclaMirada != null)
                    {
                        playerAlignmentCache.CambiarMirada(actor.anclaMirada, actor.hacerZoom, actor.nivelDeZoom);
                    }

                    if (actor.sonidosVoz != null && actor.sonidosVoz.Length > 0)
                    {
                        _sonidosLineaActual = actor.sonidosVoz;
                    }
                    break;
                }
            }
        }

        // Logica de la nota
        if (oracionActual.imagen != null)
        {
            if (notaEnCamara != null)
            {
                SpriteRenderer image = notaEnCamara.GetComponentInChildren<SpriteRenderer>();
                if (image != null) image.sprite = oracionActual.imagen;
                notaEnCamara.SetActive(true);
            }
        }
        else
        {
            if (notaEnCamara != null) notaEnCamara.SetActive(false);
        }

        // Arrancamos escritura
        _textoLineaActual = oracionActual.texto;
        if (_rutinaEscritura != null) StopCoroutine(_rutinaEscritura);

        if (usarEfectoMaquina)
        {
            if (iconoContinuar != null) iconoContinuar.SetActive(false);
            _rutinaEscritura = StartCoroutine(EscribirLetraPorLetra(_textoLineaActual));
        }
        else
        {
            textoDialogo.text = _textoLineaActual;
            textoDialogo.maxVisibleCharacters = int.MaxValue;
            EstaEscribiendo = false;
            if (iconoContinuar != null) iconoContinuar.SetActive(oraciones.Count > 0);
        }
    }

    private void CompletarOracionActual()
    {
        if (_rutinaEscritura != null)
        {
            StopCoroutine(_rutinaEscritura);
            _rutinaEscritura = null;
        }

        textoDialogo.text = _textoLineaActual;
        textoDialogo.maxVisibleCharacters = int.MaxValue;
        EstaEscribiendo = false;

        if (iconoContinuar != null) iconoContinuar.SetActive(oraciones.Count > 0);
    }

    private IEnumerator EscribirLetraPorLetra(string textoCompleto)
    {
        EstaEscribiendo = true;
        textoDialogo.text = textoCompleto;
        textoDialogo.maxVisibleCharacters = 0;
        textoDialogo.ForceMeshUpdate();

        int totalCaracteres = textoDialogo.textInfo.characterCount;
        int contadorSonido = 0;

        for (int i = 0; i < totalCaracteres; i++)
        {
            textoDialogo.maxVisibleCharacters = i + 1;

            char letra = textoDialogo.textInfo.characterInfo[i].character;
            if (!char.IsWhiteSpace(letra))
            {
                if (contadorSonido % Mathf.Max(1, sonarCadaCuantasLetras) == 0)
                {
                    ReproducirSonidoLetra();
                }
                contadorSonido++;
            }

            yield return new WaitForSeconds(tiempoEntreLetras);
        }

        EstaEscribiendo = false;
        _rutinaEscritura = null;
        if (iconoContinuar != null) iconoContinuar.SetActive(oraciones.Count > 0);
    }

    private void ReproducirSonidoLetra()
    {
        AudioClip[] clips = (_sonidosLineaActual != null && _sonidosLineaActual.Length > 0)
            ? _sonidosLineaActual
            : sonidosLetras;

        if (audioSourceVoces == null || clips == null || clips.Length == 0) return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;

        audioSourceVoces.pitch = Random.Range(pitchMin, pitchMax);
        audioSourceVoces.PlayOneShot(clip);
    }

    public void TerminarDialogo()
    {
        if (_rutinaEscritura != null)
        {
            StopCoroutine(_rutinaEscritura);
            _rutinaEscritura = null;
        }

        EstaEscribiendo = false;
        talking = false;
        _currentInventory = null;
        _sonidosDialogoActual = null;
        _sonidosLineaActual = null;

        if (panelDialogo != null) panelDialogo.SetActive(false);
        if (notaEnCamara != null) notaEnCamara.SetActive(false);
        if (interactButtonImage != null) interactButtonImage.enabled = looking;
        if (playerAlignmentCache != null) playerAlignmentCache.RestaurarFOV();
    }

    public bool EstaHablando()
    {
        return talking;
    }

    void InteractableSeen(bool isSeen)
    {
        looking = isSeen;
        if (interactButtonImage != null) interactButtonImage.enabled = looking && !talking;
    }

    private void OnEnable()
    {
        InteractRay.OnInteractSeen += InteractableSeen;
    }

    private void OnDisable()
    {
        InteractRay.OnInteractSeen -= InteractableSeen;
    }
}