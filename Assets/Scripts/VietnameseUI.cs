using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VietnameseUI
{
    private static Font font;
    private static TMP_FontAsset tmpFont;
    public static Font Font
    {
        get { if (font == null) font = Resources.Load<Font>("Fonts/GameVietnamese"); return font; }
    }
    public static TMP_FontAsset TextFont
    {
        get
        {
            if (tmpFont == null && Font != null)
            {
                tmpFont = TMP_FontAsset.CreateFontAsset(Font);
                tmpFont.name = "Vietnamese runtime font";
                tmpFont.isMultiAtlasTexturesEnabled = true;
                tmpFont.TryAddCharacters("CHIẾN THẮNG! CHƠI LẠI MÀN XE TĂNG VỀ MENU TẠM DỪNG TIẾP TỤC NÉ ĐẠN CHUỘT TRÁI SINH TỒN HẾT ĐẠN BỎ QUA CỐT TRUYỆN VỢ VÀ CON");
            }
            return tmpFont;
        }
    }
    private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
    {
        { "VietNam Solider", "Vietnam Soldier" }, { "Vietnam Solider", "Vietnam Soldier" },
        { "PLAY", "CHƠI" }, { "QUIT", "THOÁT" }, { "Continue Game", "TIẾP TỤC" },
        { "Game Over!", "THUA CUỘC!" }, { "Try again!!!", "CHƠI LẠI" },
        { "Pause Game", "TẠM DỪNG" }, { "Main Menu", "MENU CHÍNH" },
        { "EMPTY", "HẾT ĐẠN" }, { "Empty", "HẾT ĐẠN" }
    };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyToScene();
    }
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { ApplyToScene(); }
    public static void ApplyToScene()
    {
        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (Labels.TryGetValue(text.text.Trim(), out string translated)) text.text = translated;
            if (TextFont != null) text.font = TextFont;
        }
    }
}
