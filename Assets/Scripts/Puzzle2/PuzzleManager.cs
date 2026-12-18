using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

public class PuzzleManager : MonoBehaviour
{
    public static PuzzleManager Instance { get; private set; }

    [Header("Reglas del Contador")]
    public int puntajeObjetivo = 6;
    public int puntajeMinimo = -3;
    public int puntosSincero = 2;
    public int puntosMentiroso = -1;

    [Header("Referencias de Escena")]
    [Tooltip("Objeto de Él, Pájaro™ ya ubicado en la escena. Arranca oculto automáticamente.")]
    public GameObject pajaroObjeto;
    [Tooltip("Prefab del queso (con el script QuesoPuzzleItem).")]
    public GameObject quesoPrefab;
    [Tooltip("Opcional: si está vacío, el queso aparece en la posición exacta del Pájaro.")]
    public Transform puntoSpawnQueso;
    [Tooltip("Objeto del hueco en el piso (ya ubicado en la escena con SceneChanger hacia SCN_Tunels_LVL). Arranca oculto.")]
    public GameObject huecoSalidaObjeto;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoAparicionPajaro;
    [Range(0f, 1f)] public float volumenAparicion = 1f;

    [Header("Cinemática en Video")]
    public VideoPlayer videoPlayer;
    [Tooltip("Panel UI fullscreen (fondo negro) que contiene el RawImage del video.")]
    public GameObject panelVideo;
    public RawImage videoRawImage;

    [Header("Saltear Cinemática (ESC mantenido)")]
    public float tiempoMantenerEscape = 1.5f;
    [Tooltip("Opcional: texto o contenedor 'Mantené ESC para saltear'.")]
    public GameObject indicadorSkipObjeto;
    [Tooltip("Opcional: Image con Type = Filled para mostrar el progreso del ESC.")]
    public Image barraProgresoSkip;

    public int PuntajeActual { get; private set; } = 0;

    private SurrealPuzzleNPC _ultimoNPC;
    private bool _cinematicaEnCurso = false;
    private bool _cinematicaCompletada = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
        }
    }

    private void Start()
    {
        PuntajeActual = 0;
        _ultimoNPC = null;

        if (pajaroObjeto != null) pajaroObjeto.SetActive(false);
        if (huecoSalidaObjeto != null) huecoSalidaObjeto.SetActive(false);
        if (panelVideo != null) panelVideo.SetActive(false);
        if (indicadorSkipObjeto != null) indicadorSkipObjeto.SetActive(false);
        if (barraProgresoSkip != null) barraProgresoSkip.fillAmount = 0f;
    }

    /// <summary>
    /// Actualiza el puntaje si no se repitió el mismo NPC y devuelve el puntaje resultante.
    /// </summary>
    public int RegistrarInteraccionNPC(SurrealPuzzleNPC npc, out bool esRepetido)
    {
        if (npc == _ultimoNPC)
        {
            esRepetido = true;
            Debug.Log($"[Puzzle2] NPC repetido ({npc.name}). Puntaje sin cambios: {PuntajeActual}");
            return PuntajeActual;
        }

        esRepetido = false;
        _ultimoNPC = npc;

        int delta = (npc.tipo == SurrealPuzzleNPC.TipoPrimitiva.Sincero) ? puntosSincero : puntosMentiroso;
        PuntajeActual = Mathf.Max(puntajeMinimo, PuntajeActual + delta);

        Debug.Log($"[Puzzle2] {npc.name} ({npc.tipo}) -> {(delta >= 0 ? "+" : "")}{delta} | Puntaje actual: {PuntajeActual}");

        ActualizarVisibilidadPajaro();
        return PuntajeActual;
    }

    private void ActualizarVisibilidadPajaro()
    {
        if (_cinematicaCompletada || pajaroObjeto == null) return;

        bool debeAparecer = PuntajeActual >= puntajeObjetivo;
        if (pajaroObjeto.activeSelf != debeAparecer)
        {
            pajaroObjeto.SetActive(debeAparecer);

            if (debeAparecer && audioSource != null && sonidoAparicionPajaro != null)
            {
                audioSource.PlayOneShot(sonidoAparicionPajaro, volumenAparicion);
            }

            Debug.Log(debeAparecer
                ? "<color=cyan>[Puzzle2] ¡Él, Pájaro™ ha aparecido!</color>"
                : "<color=yellow>[Puzzle2] El puntaje bajó de 6. Él, Pájaro™ desapareció.</color>");
        }
    }

    public void IniciarCinematicaPajaro()
    {
        if (_cinematicaEnCurso || _cinematicaCompletada) return;
        StartCoroutine(RutinaCinematica());
    }

    private IEnumerator RutinaCinematica()
    {
        _cinematicaEnCurso = true;

        // 1. Bloquear jugador y desactivar PauseManager para que ESC no abra la pausa
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        PlayerMovement playerMovement = playerObj != null ? playerObj.GetComponent<PlayerMovement>() : null;
        PlayerInteraction playerInteraction = playerObj != null ? playerObj.GetComponent<PlayerInteraction>() : null;
        Rigidbody playerRb = playerObj != null ? playerObj.GetComponent<Rigidbody>() : null;
        PauseManager pauseManager = FindFirstObjectByType<PauseManager>();

        if (playerMovement != null) playerMovement.enabled = false;
        if (playerInteraction != null) playerInteraction.enabled = false;
        if (pauseManager != null) pauseManager.enabled = false;

        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }

        // 2. Reproducir video en pantalla completa (si está configurado)
        if (videoPlayer != null && videoPlayer.clip != null)
        {
            if (panelVideo != null) panelVideo.SetActive(true);
            if (indicadorSkipObjeto != null) indicadorSkipObjeto.SetActive(false);
            if (barraProgresoSkip != null) barraProgresoSkip.fillAmount = 0f;

            bool videoTermino = false;
            void AlTerminarVideo(VideoPlayer vp) => videoTermino = true;

            videoPlayer.loopPointReached += AlTerminarVideo;
            videoPlayer.renderMode = VideoRenderMode.APIOnly;
            videoPlayer.Prepare();

            while (!videoPlayer.isPrepared)
            {
                yield return null;
            }

            if (videoRawImage != null)
            {
                videoRawImage.texture = videoPlayer.texture;
            }

            videoPlayer.Play();

            float tiempoEscape = 0f;
            while (!videoTermino)
            {
                bool manteniendoEscape = Keyboard.current != null && Keyboard.current.escapeKey.isPressed;

                if (manteniendoEscape)
                {
                    tiempoEscape += Time.unscaledDeltaTime;

                    if (indicadorSkipObjeto != null && !indicadorSkipObjeto.activeSelf)
                        indicadorSkipObjeto.SetActive(true);

                    if (barraProgresoSkip != null)
                        barraProgresoSkip.fillAmount = Mathf.Clamp01(tiempoEscape / tiempoMantenerEscape);

                    if (tiempoEscape >= tiempoMantenerEscape)
                    {
                        Debug.Log("[Puzzle2] Cinemática salteada por el jugador.");
                        break;
                    }
                }
                else if (tiempoEscape > 0f)
                {
                    tiempoEscape = 0f;
                    if (barraProgresoSkip != null) barraProgresoSkip.fillAmount = 0f;
                    if (indicadorSkipObjeto != null && indicadorSkipObjeto.activeSelf)
                        indicadorSkipObjeto.SetActive(false);
                }

                yield return null;
            }

            videoPlayer.loopPointReached -= AlTerminarVideo;
            videoPlayer.Stop();

            if (indicadorSkipObjeto != null) indicadorSkipObjeto.SetActive(false);
            if (barraProgresoSkip != null) barraProgresoSkip.fillAmount = 0f;
            if (panelVideo != null) panelVideo.SetActive(false);
        }
        else
        {
            Debug.LogWarning("[Puzzle2] No hay VideoPlayer o VideoClip asignado. Continuando directo al queso.");
            yield return new WaitForSeconds(0.5f);
        }

        // 3. Reemplazar a Él, Pájaro™ por el queso
        _cinematicaCompletada = true;
        Vector3 posQueso = puntoSpawnQueso != null
            ? puntoSpawnQueso.position
            : (pajaroObjeto != null ? pajaroObjeto.transform.position : Vector3.zero);

        if (pajaroObjeto != null) pajaroObjeto.SetActive(false);

        if (quesoPrefab != null)
        {
            Instantiate(quesoPrefab, posQueso, Quaternion.identity);
        }
        else
        {
            Debug.LogWarning("[Puzzle2] Falta asignar quesoPrefab en el PuzzleManager.");
        }

        // 4. Devolver control y volver a bloquear/ocultar el cursor
        yield return null;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playerMovement != null) playerMovement.enabled = true;
        if (playerInteraction != null) playerInteraction.enabled = true;

        // Esperamos a que suelte ESC antes de reactivar la pausa
        yield return new WaitWhile(() => Keyboard.current != null && Keyboard.current.escapeKey.isPressed);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (pauseManager != null) pauseManager.enabled = true;

        _cinematicaEnCurso = false;
    }

    public void AlAgarrarQueso()
    {
        if (huecoSalidaObjeto != null)
        {
            huecoSalidaObjeto.SetActive(true);
            Debug.Log("<color=green>[Puzzle2] Queso agarrado. ¡Se abrió el hueco hacia los túneles!</color>");
        }
        else
        {
            Debug.LogWarning("[Puzzle2] Falta asignar huecoSalidaObjeto en el PuzzleManager.");
        }
    }
}