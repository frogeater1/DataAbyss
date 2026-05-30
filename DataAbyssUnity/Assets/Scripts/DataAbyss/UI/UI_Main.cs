using FairyGUI;
using UnityEngine;

namespace UI
{
    public partial class UI_Main
    {
        private const int DecryptListItemCount = 10;

        partial void Init()
        {
            Game.Instance.uiMain = this;
            
            m_decryptList.SetVirtualAndLoop();
            m_decryptList.itemRenderer = RenderDecryptListItem;
            m_decryptList.numItems = DecryptListItemCount;
        }

        private void RenderDecryptListItem(int index, GObject item)
        {
            string itemName = $"Item {index + 1}";

            GButton button = item.asButton;
            if (button != null)
                button.title = itemName;

            UI_DecryptListItem decryptListItem = item as UI_DecryptListItem;
            if (decryptListItem != null && decryptListItem.m_subtitle != null)
                decryptListItem.m_subtitle.text = itemName;
        }
    }
}
