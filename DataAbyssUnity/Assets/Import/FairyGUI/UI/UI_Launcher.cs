/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace UI
{
    public partial class UI_Launcher : GComponent
    {
        public GButton m_start;
        public GTextField m_test;
        public const string URL = "ui://wgi0m31zrtsg1";

        public static UI_Launcher CreateInstance()
        {
            return (UI_Launcher)UIPackage.CreateObject("UI", "Launcher");
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_start = (GButton)GetChildAt(0);
            m_test = (GTextField)GetChildAt(1);
            Init();
        }
        partial void Init();
    }
}