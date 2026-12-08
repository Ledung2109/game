using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Original story told through pixel-art panels, unscaled transitions and typewriter narration.
public class IntroSequence : MonoBehaviour
{
    public static readonly string[] Titles = { "ĐƯỜNG VỀ PHÍA NAM", "CUỘC PHỤC KÍCH", "NGƯỜI CÒN LẠI", "MỘT LỜI HẸN", "KHÁT VỌNG TRỞ VỀ" };
    public static readonly string[] Narration =
    {
        "Trên đường tiến vào giải phóng miền Nam, một đơn vị Quân Giải phóng băng qua những cánh rừng. Trong đội hình ấy, anh mang theo một bức ảnh nhỏ của vợ và con — cùng lời hẹn sẽ trở về.",
        "Rồi tiếng súng bất ngờ xé toạc khu rừng. Đơn vị rơi vào một trận phục kích. Giữa khói lửa và những tiếng gọi nhau, anh bị sức ép của một vụ nổ hất xuống sau thân cây đổ...",
        "Khi tỉnh lại, khu rừng đã lặng đi. Những người đồng đội cùng anh hành quân không còn nữa. Chỉ mình anh sống sót. Anh siết chặt bức ảnh gia đình, cố đứng dậy giữa nỗi đau mất mát.",
        "Trong khoảnh khắc tuyệt vọng, anh nhớ bàn tay của vợ, nhớ tiếng con gọi mỗi chiều bên hiên nhà. Ở nơi ấy, vẫn có hai người đang chờ anh. Lời hẹn ngày lên đường lại vang lên: “Anh sẽ trở về.”",
        "Anh cất bức ảnh vào ngực áo và nhặt lại khẩu súng. Con đường phía trước vẫn còn hiểm nguy. Nhưng anh phải sống, phải tiếp tục bước đi — để một ngày được trở về ôm vợ và con."
    };
    private GameObject root;
    private RawImage picture;
    private Image shade;
    private TMP_Text title, narration, counter, hint;
    private CanvasGroup group;
    private Action completed;
    private float elapsed;
    private int index;
    public bool IsActive => root != null && root.activeSelf;
    public int CurrentPage => index;
    public int PageCount => Narration.Length;

    public void Begin(Action onCompleted)
    {
        if (root != null) Destroy(root);
        completed = onCompleted;
        root = new GameObject("Cốt truyện mở đầu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        Canvas canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1000;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
        group = root.GetComponent<CanvasGroup>();
        picture = Element<RawImage>("Tranh", root.transform, Vector2.zero, Vector2.one);
        shade = Element<Image>("Màn tối chuyển cảnh", root.transform, Vector2.zero, Vector2.one); shade.color = Color.black; shade.raycastTarget = false;
        Image top = Element<Image>("Dải trên", root.transform, new Vector2(0, .9f), Vector2.one); top.color = new Color(0, 0, 0, .8f);
        Image bottom = Element<Image>("Khung lời kể", root.transform, Vector2.zero, new Vector2(1, .31f)); bottom.color = new Color(.015f, .025f, .02f, .93f);
        title = Text("Tên cảnh", root.transform, new Vector2(.055f, .245f), new Vector2(.9f, .3f), 34);
        title.color = new Color(1f, .84f, .47f);
        narration = Text("Lời kể", root.transform, new Vector2(.055f, .065f), new Vector2(.94f, .235f), 30);
        counter = Text("Số cảnh", root.transform, new Vector2(.04f, .915f), new Vector2(.4f, .975f), 24);
        hint = Text("Hướng dẫn", root.transform, new Vector2(.055f, .015f), new Vector2(.7f, .06f), 20);
        hint.text = "Space / Enter: đọc tiếp"; hint.color = new Color(.8f, .81f, .75f);
        Button next = Button("Đọc tiếp", root.transform, new Vector2(.8f, .015f), new Vector2(.95f, .06f)); next.onClick.AddListener(Advance);
        Button skip = Button("Bỏ qua", root.transform, new Vector2(.83f, .92f), new Vector2(.96f, .975f)); skip.onClick.AddListener(Skip);
        ShowPage(0);
    }
    private static T Element<T>(string name, Transform parent, Vector2 min, Vector2 max) where T : Component
    {
        GameObject obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        return obj.AddComponent<T>();
    }
    private static TMP_Text Text(string name, Transform parent, Vector2 min, Vector2 max, float size)
    {
        TMP_Text text = Element<TextMeshProUGUI>(name, parent, min, max);
        text.font = VietnameseUI.TextFont; text.fontSize = size; text.color = Color.white;
        text.enableAutoSizing = true; text.fontSizeMin = size - 5; text.fontSizeMax = size;
        text.alignment = TextAlignmentOptions.TopLeft; text.raycastTarget = false;
        return text;
    }
    private static Button Button(string label, Transform parent, Vector2 min, Vector2 max)
    {
        Image background = Element<Image>(label, parent, min, max); background.color = new Color(.13f, .16f, .1f, .95f);
        Button button = background.gameObject.AddComponent<Button>(); button.targetGraphic = background;
        TMP_Text text = Text(label, background.transform, Vector2.zero, Vector2.one, 24);
        text.alignment = TextAlignmentOptions.Center; text.text = label;
        return button;
    }
    private void ShowPage(int page)
    {
        index = page; elapsed = 0;
        int image = page < 4 ? page + 1 : 3;
        picture.texture = Resources.Load<Texture2D>("Story/Scene" + image);
        title.text = Titles[page]; narration.text = Narration[page]; narration.maxVisibleCharacters = 0;
        counter.text = $"LỜI HẸN TRỞ VỀ  •  {page + 1}/{Narration.Length}";
    }
    public void Advance()
    {
        if (!IsActive) return;
        if (narration.maxVisibleCharacters < Narration[index].Length) { elapsed = Narration[index].Length / 32f; narration.maxVisibleCharacters = Narration[index].Length; return; }
        if (index + 1 < Narration.Length) ShowPage(index + 1); else Skip();
    }
    public void Skip()
    {
        if (!IsActive) return;
        root.SetActive(false); Destroy(root); root = null;
        Action callback = completed; completed = null; callback?.Invoke();
    }
    private void Update()
    {
        if (!IsActive) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { Skip(); return; }
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) Advance();
        Tick(Time.unscaledDeltaTime);
    }
    public void Tick(float delta)
    {
        if (!IsActive || delta < 0) return;
        elapsed += delta;
        narration.maxVisibleCharacters = Mathf.Min(Narration[index].Length, Mathf.FloorToInt(elapsed * 32));
        Color color = shade.color; color.a = 1 - Mathf.Clamp01(elapsed / .45f); shade.color = color;
        if (picture.texture != null)
        {
            float screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float imageAspect = (float)picture.texture.width / picture.texture.height;
            float zoom = 1.025f + Mathf.Min(elapsed, 12) * .002f;
            float width = Mathf.Min(1, screenAspect / imageAspect) / zoom;
            float height = Mathf.Min(1, imageAspect / screenAspect) / zoom;
            picture.uvRect = new Rect((1 - width) * .5f, (1 - height) * .5f, width, height);
        }
        if (elapsed > Narration[index].Length / 32f + 4f) Advance();
    }
    private void OnDestroy() { if (root != null) Destroy(root); completed = null; }
}
