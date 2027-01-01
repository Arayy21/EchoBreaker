using System;
using UnityEngine;

// Urutan zona permainan: Zone1 -> Zone2 -> Zone3 -> ... -> Zone5.
// Zona yang tidak ada di Build Settings dilewati otomatis, jadi urutan
// Zone1 -> Zone3 -> Zone5 berjalan walau Zone2 dan Zone4 belum dibuat.
public static class ZoneRoute
{
    public static readonly string[] Order =
    {
        "Zone1", "Zone2", "Zone3", "Zone4", "Zone5", "Zone6", "Zone7", "Zone8", "Zone9"
    };

    // Nama scene zona berikutnya yang tersedia di Build Settings; null bila tidak ada (zona terakhir)
    public static string NextOf(string currentScene)
    {
        int index = Array.IndexOf(Order, currentScene);
        if (index < 0) return null;

        for (int i = index + 1; i < Order.Length; i++)
        {
            if (Application.CanStreamedLevelBeLoaded(Order[i])) return Order[i];
        }
        return null;
    }

    public static bool IsFinal(string currentScene)
    {
        return NextOf(currentScene) == null;
    }

    // "Zone5" -> 5. Mengembalikan 0 jika bukan nama zona.
    public static int NumberOf(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith("Zone")) return 0;

        int number;
        return int.TryParse(sceneName.Substring(4), out number) ? number : 0;
    }

    // Catat zona selesai: zona (nomor + 1) terbuka. Dibaca nanti oleh menu Zone Select.
    public static void MarkCleared(string sceneName)
    {
        int number = NumberOf(sceneName);
        if (number <= 0) return;

        int unlocked = PlayerPrefs.GetInt(PlayerProgress.ZoneUnlockedKey, 1);
        if (number + 1 > unlocked)
        {
            PlayerPrefs.SetInt(PlayerProgress.ZoneUnlockedKey, number + 1);
            PlayerPrefs.Save();
        }
    }
}
