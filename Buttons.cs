namespace ModMenuTemplate
{
    public static class Buttons
    {
        internal static MainCategorie[] Create(Plugin plugin)
        {
            return new MainCategorie[]
            {
                new MainCategorie("Settings")
                {
                    categories = new Categorie[]
                    {
                        new Categorie("Menu Settings")
                        {
                            mods = new Mod[]
                            {
                                new Mod(
                                    "Right Handed Menu [B]",
                                    "Open the menu with the right controller.",
                                    () => plugin.RightHanded.Value = true,
                                    () => plugin.RightHanded.Value = false)
                                { enabled = plugin.RightHanded.Value },
                                new Mod(
                                    "Toggle Menu Opening",
                                    "Press to open or close the menu instead of holding the button.",
                                    () => plugin.ToggleMenu.Value = true,
                                    () => plugin.ToggleMenu.Value = false)
                                { enabled = plugin.ToggleMenu.Value },
                                new Mod(
                                    "Menu Animation",
                                    "Animate the menu and pointer.",
                                    () => plugin.Animate.Value = true,
                                    () => plugin.Animate.Value = false)
                                { enabled = plugin.Animate.Value }
                            }
                        }
                    }
                }
            };
        }
    }
}
