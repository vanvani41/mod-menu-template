# Mod Menu Template

Mod menu template for Gorilla Tag. Uses BepInEx loader and Harmony patcher. Even with built-in mods, it looks VERY GOOD!

## Requirements

- Gorilla Tag PCVR version and BepInEx (install with [monkemodmanager](https://github.com/NgbatzYT/MonkeModManager/));
- .NET SDK 8 or later;
- Visual Studio 2026 (recommended ide);

## How to fix errors

When you open the project for the first time, you will get 8-11 errors because it can't find folders and assemblies in them. To fix them all, go to .csproj file and change GameDir to your gt's path

## Menu controls

Hold Y to open the menu, unhold to close. The right hand controls the pointer. Press with trigger/buttons. The hand holding the menu cannot press so don't worry.

Under **Settings → Menu Settings**, enable **Right Handed Menu** to swap the hands, it is off by default. **Menu Animation** controls the opening, closing, highlight and pointer animations.

The pointer projects onto the menu plane and smoothly changes from a flat marker to a sphere when the pointing hand approaches the panel.

## How to add tabs, categories and mods

Add Mods and Categories in `Buttons.Create`. `MainCategorie` appears as a top-level tab. A `Categorie` opens a nested page. Both can contain arrays of `categories and/or mods`.

```csharp
new MainCategorie("Visuals")
{
    categories = new Categorie[]
    {
        new Categorie("Labels")
        {
            mods = new Mod[]
            {
                new Mod
                {
                    name = "Example",
                    desc = "Shown when the pointer hovers over this mod.",
                    onEnable = () => UnityEngine.Debug.Log("Enabled"),
                    onDisable = () => UnityEngine.Debug.Log("Disabled")
                }
            }
        }
    }
}
```

Add the example to the array returned by `Create`. You can also put `mods` directly on a main category or nest additional categories. The arrays are optional and default to empty. Null entries and entries with empty names are skipped.

`onEnable` runs when a mod is switched on and `onDisable` runs when it is switched off. Each callback is optional and can contain one or more statements. The `enabled` field sets the initial switch state. To persist settings, bind them with BepInEx configuration as shown in `Plugin.cs` and the built-in menu settings.

## License

This template is under the [Apache License 2.0](LICENSE). You may use, modify, and redistribute it, including in commercial projects, subject to the license. When redistributing, include a copy of the license and clearly mark any modified files. When distributing derivative works, retain the applicable attribution notices from NOTICE. The license includes a patent grant with termination conditions, provides no trademark rights and disclaims warranties. See `LICENSE` for the complete terms.
