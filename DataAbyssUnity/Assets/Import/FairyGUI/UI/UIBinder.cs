/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;

namespace UI
{
    public class UIBinder
    {
        public static void BindAll()
        {
            UIObjectFactory.SetPackageItemExtension(UI_Main.URL, typeof(UI_Main));
            UIObjectFactory.SetPackageItemExtension(UI_Launcher.URL, typeof(UI_Launcher));
            UIObjectFactory.SetPackageItemExtension(UI_Curtain.URL, typeof(UI_Curtain));
            UIObjectFactory.SetPackageItemExtension(UI_DecryptListItem.URL, typeof(UI_DecryptListItem));
            UIObjectFactory.SetPackageItemExtension(UI_RemainingTimeProgress.URL, typeof(UI_RemainingTimeProgress));
        }
    }
}