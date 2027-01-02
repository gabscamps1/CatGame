using UnityEngine;

namespace CatGame.Capabilities.UISystem
{
    /// <summary>
    /// Liga os objetos da lista ao carregar a cena para que eles se inicializem.
    /// Permite deixar os painéis desligados no editor.
    /// </summary>
    [DisallowMultipleComponent]
    public class PanelActivator : MonoBehaviour
    {
        [SerializeField] private GameObject[] objectsToActivate;

        private void Awake()
        {
            // Cada painel se registra e se desliga no próprio Start.
            foreach (GameObject target in objectsToActivate)
                target.SetActive(true);
        }
    }
}
