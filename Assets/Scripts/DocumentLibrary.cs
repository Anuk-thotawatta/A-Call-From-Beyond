using System.Collections.Generic;
using UnityEngine;

public static class DocumentLibrary
{
    static readonly Dictionary<string, Sprite> pages = new Dictionary<string, Sprite>();

    public static void Register(string id, Sprite page)
    {
        if (string.IsNullOrEmpty(id) || page == null) return;
        pages[id] = page;
    }

    public static bool TryGet(string id, out Sprite page) => pages.TryGetValue(id, out page);

    public static IEnumerable<string> Ids => pages.Keys;
}