using UnityEngine;

public class SurrealPuzzleNPC : MonoBehaviour, IInteractable
{
    public enum TipoPrimitiva
    {
        Sincero,
        Mentiroso
    }

    [Header("Identidad")]
    public TipoPrimitiva tipo = TipoPrimitiva.Sincero;

    [Header("Si habla dos veces seguidas con este NPC")]
    [Tooltip("Ej: '¿Qué más querés que te diga? No tengo nada nuevo.'")]
    public DialogoData[] dialogosRepetido;

    [Header("Diálogos - Si es MENTIROSO (-1 punto)")]
    public DialogoData[] dialogosMentiroso;

    [Header("Diálogos - Si es SINCERO (+2 puntos)")]
    [Tooltip("Puntaje menor a 0 (-3 a -1)")]
    public DialogoData[] dialogosNegativos;
    [Tooltip("Puntaje entre 0 y 3")]
    public DialogoData[] dialogosDe0a3;
    [Tooltip("Puntaje entre 4 y 5")]
    public DialogoData[] dialogosDe4a5;
    [Tooltip("Puntaje mayor o igual a 6 (Él, Pájaro™ ya apareció)")]
    public DialogoData[] dialogos6oMas;

    private DialogoData _ultimoDialogoUsado;

    public void Interact(GameObject player)
    {
        if (DialogueManager.Instance == null || PuzzleManager.Instance == null) return;

        if (DialogueManager.Instance.EstaHablando())
        {
            DialogueManager.Instance.MostrarSiguienteOracion();
            return;
        }

        int puntaje = PuzzleManager.Instance.RegistrarInteraccionNPC(this, out bool esRepetido);
        DialogoData dialogoAEjecutar = SeleccionarDialogo(puntaje, esRepetido);

        if (dialogoAEjecutar == null)
        {
            Debug.LogWarning($"[SurrealPuzzleNPC] Falta asignar diálogo en '{gameObject.name}' (repetido={esRepetido}, puntaje={puntaje}).");
            return;
        }

        Inventory inventarioJugador = player.GetComponent<Inventory>();
        DialogueManager.Instance.EmpezarDialogo(dialogoAEjecutar, inventarioJugador);
    }

    private DialogoData SeleccionarDialogo(int puntaje, bool esRepetido)
    {
        if (esRepetido)
        {
            return ElegirAlAzarSinRepetir(dialogosRepetido);
        }

        if (tipo == TipoPrimitiva.Mentiroso)
        {
            return ElegirAlAzarSinRepetir(dialogosMentiroso);
        }

        // Sincero: 4 rangos de puntaje
        if (puntaje < 0) return ElegirAlAzarSinRepetir(dialogosNegativos);
        if (puntaje <= 3) return ElegirAlAzarSinRepetir(dialogosDe0a3);
        if (puntaje <= 5) return ElegirAlAzarSinRepetir(dialogosDe4a5);
        return ElegirAlAzarSinRepetir(dialogos6oMas);
    }

    private DialogoData ElegirAlAzarSinRepetir(DialogoData[] lista)
    {
        if (lista == null || lista.Length == 0) return null;
        if (lista.Length == 1) return lista[0];

        DialogoData elegido = null;
        for (int intento = 0; intento < 5; intento++)
        {
            elegido = lista[Random.Range(0, lista.Length)];
            if (elegido != null && elegido != _ultimoDialogoUsado) break;
        }

        _ultimoDialogoUsado = elegido;
        return elegido;
    }
}