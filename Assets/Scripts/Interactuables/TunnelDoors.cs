using UnityEngine;

public class TunnelDoors : MonoBehaviour, IInteractable, IOutlined
{
    [Header("Bloqueo Opcional (Dejar vacío en puertas normales)")]
    [Tooltip("Si se asigna un NPC, la puerta solo abre cuando ya entregó su misión.")]
    [SerializeField] private OficinistaNPC npcRequerido;
    [Tooltip("Misión global que mantiene la puerta abierta aunque recargue la escena.")]
    [SerializeField] private MissionNames misionRequerida = MissionNames.Default;
    [Tooltip("Diálogos de amenaza que salen en orden y luego vuelven a empezar.")]
    [SerializeField] private DialogoData[] dialogosBloqueada;

    private SceneChanger _sceneChanger;
    private GameScenes _gameScene;
    private int _indiceDialogoBloqueada = 0;

    private void Awake()
    {
        _sceneChanger = GetComponent<SceneChanger>();
        _gameScene = _sceneChanger.escenaDestino;
    }

    public void Interact(GameObject interactor)
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.EstaHablando())
        {
            DialogueManager.Instance.MostrarSiguienteOracion();
            return;
        }

        if (!EstaDesbloqueada())
        {
            MostrarDialogoAmenaza(interactor);
            return;
        }

        _sceneChanger.ChangeScene(_gameScene);
    }

    private bool EstaDesbloqueada()
    {
        bool requiereNPC = npcRequerido != null;
        bool requiereMision = misionRequerida != MissionNames.Default;

        if (!requiereNPC && !requiereMision) return true;

        if (requiereNPC && npcRequerido.yaEntregado) return true;
        if (requiereMision && GlobalMissions.GetMission(misionRequerida.ToString())) return true;

        return false;
    }

    private void MostrarDialogoAmenaza(GameObject interactor)
    {
        if (dialogosBloqueada == null || dialogosBloqueada.Length == 0 || DialogueManager.Instance == null)
        {
            Debug.LogWarning($"[TunnelDoors] La puerta '{gameObject.name}' está bloqueada pero no tiene diálogos asignados.");
            return;
        }

        DialogoData dialogoActual = dialogosBloqueada[_indiceDialogoBloqueada];
        _indiceDialogoBloqueada = (_indiceDialogoBloqueada + 1) % dialogosBloqueada.Length;

        if (dialogoActual == null) return;

        Inventory inventario = interactor.GetComponent<Inventory>();
        DialogueManager.Instance.EmpezarDialogo(dialogoActual, inventario);
    }
}