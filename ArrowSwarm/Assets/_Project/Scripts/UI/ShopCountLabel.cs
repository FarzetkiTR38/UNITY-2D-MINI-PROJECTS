namespace ArrowSwarm.UI
{
    using ArrowSwarm.Core;
    using TMPro;
    using UnityEngine;

    /// <summary>Writes a Starter Pack item count ("×5") from GameConfig so the shop never hard-codes amounts.</summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class ShopCountLabel : MonoBehaviour
    {
        public enum Item { Tips, Freezes }

        [SerializeField] private Item _item;

        private void OnEnable()
        {
            var config = GameManager.HasInstance ? GameManager.Instance.Config : null;
            if (config == null) return;
            int count = _item == Item.Tips ? config.StarterPackTips : config.StarterPackFreezes;
            GetComponent<TextMeshProUGUI>().text = "×" + count;
        }
    }
}
