using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModMenuTemplate
{
    public class Categorie
    {
        public string name;
        public Categorie[] categories = Array.Empty<Categorie>();
        public Mod[] mods = Array.Empty<Mod>();

        public Categorie() { }
        public Categorie(string name) { this.name = name; }
    }

    public sealed class MainCategorie : Categorie
    {
        public MainCategorie() { }
        public MainCategorie(string name) : base(name) { }
    }

    public class Mod
    {
        public string name;
        public string desc;
        public Action onEnable;
        public Action onDisable;
        public bool enabled;

        public Mod() { }
        public Mod(string name, string desc, Action onEnable, Action onDisable)
        {
            this.name = name; this.desc = desc;
            this.onEnable = onEnable; this.onDisable = onDisable;
        }

        public void Toggle()
        {
            bool next = !enabled;
            try
            {
                if (next) onEnable?.Invoke();
                else onDisable?.Invoke();
                enabled = next;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }

    internal sealed class MenuEntry
    {
        internal readonly string Name;
        internal readonly Categorie Category;
        internal readonly Mod Mod;
        internal MenuEntry(Categorie category) { Name = category.name; Category = category; }
        internal MenuEntry(Mod mod) { Name = mod.name; Mod = mod; }
    }

    internal static class MenuRegistry
    {
        internal static readonly List<MainCategorie> Tabs = new List<MainCategorie>();

        internal static void Load(Plugin plugin)
        {
            Tabs.Clear();
            foreach (var category in Buttons.Create(plugin))
                if (category != null && !string.IsNullOrEmpty(category.name)) Tabs.Add(category);
        }

        internal static List<MenuEntry> Entries(Categorie category)
        {
            var entries = new List<MenuEntry>();
            if (category.categories != null)
                foreach (var child in category.categories)
                    if (child != null && !string.IsNullOrEmpty(child.name)) entries.Add(new MenuEntry(child));
            if (category.mods != null)
                foreach (var mod in category.mods)
                    if (mod != null && !string.IsNullOrEmpty(mod.name)) entries.Add(new MenuEntry(mod));
            return entries;
        }
    }
}
