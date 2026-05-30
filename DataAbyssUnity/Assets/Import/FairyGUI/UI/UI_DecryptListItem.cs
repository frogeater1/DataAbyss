/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace UI
{
    public partial class UI_DecryptListItem : GButton
    {
        public struct button
        {
            public const int up = 0;
            public const int down = 1;
            public const int over = 2;
            public const int selectedOver = 3;
        }
        public GGraph m_bg_up;
        public GGraph m_bg_down;
        public GGraph m_bg_over;
        public GTextField m_subtitle;
        public const string URL = "ui://wgi0m31zrtsg4";

        public static UI_DecryptListItem CreateInstance()
        {
            return (UI_DecryptListItem)UIPackage.CreateObject("UI", "DecryptListItem");
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg_up = (GGraph)GetChildAt(0);
            m_bg_down = (GGraph)GetChildAt(1);
            m_bg_over = (GGraph)GetChildAt(2);
            m_subtitle = (GTextField)GetChildAt(4);
            Init();
        }
        partial void Init();
    }
}