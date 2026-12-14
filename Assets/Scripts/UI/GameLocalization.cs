using UnityEngine;

/// <summary>Small built-in UI dictionary for the game's supported languages.</summary>
public static class GameLocalization
{
    public static string Get(string key)
    {
        int language = GameSettings.Language;
        switch (key)
        {
            case "paused": return Pick(language, "PAUSED", "DIJEDA", "MANDHEG");
            case "continue": return Pick(language, "Play", "Lanjutkan", "Terusake");
            case "settings": return Pick(language, "Settings", "Pengaturan", "Setelan");
            case "exit": return Pick(language, "Exit to Main Menu", "Keluar ke Menu Utama", "Metu menyang Menu Utama");
            case "master_volume": return Pick(language, "Master Volume", "Volume Utama", "Volume Utama");
            case "fullscreen": return Pick(language, "Fullscreen", "Layar Penuh", "Layar Kebak");
            case "vsync": return Pick(language, "VSync", "VSync", "VSync");
            case "minimap": return Pick(language, "Corner Minimap", "Minimap Pojok", "Peta Cilik Pojok");
            case "language": return Pick(language, "Language", "Bahasa", "Basa");
            case "key_bindings": return Pick(language, "Key Bindings", "Pengaturan Tombol", "Pangaturan Tombol");
            case "reset": return Pick(language, "Reset to Defaults", "Kembalikan Pengaturan", "Balekake Setelan Wiwitan");
            case "back": return Pick(language, "Back", "Kembali", "Mbalik");
            case "settings_title": return Pick(language, "SETTINGS", "PENGATURAN", "SETELAN");
            case "keybind_title": return Pick(language, "KEY BINDINGS", "PENGATURAN TOMBOL", "PANGATURAN TOMBOL");
            case "language_english": return "English";
            case "language_indonesia": return "Indonesia";
            case "language_jawa": return "Jawa";
            default: return key;
        }
    }

    static string Pick(int language, string english, string indonesia, string jawa)
    {
        return language == 1 ? indonesia : language == 2 ? jawa : english;
    }
}
