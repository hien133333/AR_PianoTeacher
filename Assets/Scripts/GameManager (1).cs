using UnityEngine;
using TMPro;

[System.Serializable]
public class SongEntry { public string title; public string resourcePath; }

public class GameManager : MonoBehaviour
{
    [Header("Panels (keo tung panel vao day)")]
    public GameObject homePanel;
    public GameObject levelsPanel;
    public GameObject playPanel;
    public GameObject resultPanel;

    [Header("Game")]
    public SongPlayer player;               // SongPlayer tren ImageTarget
    public SongEntry[] songs;               // dien 3 bai trong Inspector

    [Header("Chu tren man hinh Play")]
    public TMP_Text hudText;

    [Header("Chu tren man hinh Ket qua")]
    public TMP_Text resultTitleText;
    public TMP_Text resultScoreText;
    public TMP_Text resultDetailText;
    public TMP_Text historyText;

    int currentIndex = -1;
    bool autoPlay = false;

    void Start()
    {
        player.keyboardShortcuts = false;
        player.showDebugGUI = false;
        player.OnSongFinished += OnSongFinished;
        ShowHome();
    }

    void Update()
    {
        if (playPanel == null || !playPanel.activeSelf || hudText == null) return;
        if (!player.IsPlaying) return;
        int cd = player.CountdownLeft;
        string head = cd > 0 ? "Bat dau sau " + cd : player.SongTitle;
        if (autoPlay) hudText.text = head + "\n(tu choi)";
        else hudText.text = head + "\nDiem: " + player.Score + "   " + player.Message;
    }

    void Show(GameObject p)
    {
        if (homePanel) homePanel.SetActive(p == homePanel);
        if (levelsPanel) levelsPanel.SetActive(p == levelsPanel);
        if (playPanel) playPanel.SetActive(p == playPanel);
        if (resultPanel) resultPanel.SetActive(p == resultPanel);
    }

    // ===== Cac ham nay gan vao OnClick cua nut =====
    public void ShowHome() { player.StopSong(); Show(homePanel); }
    public void ShowLevels() { player.StopSong(); Show(levelsPanel); }
    public void SetAutoPlay(bool value) { autoPlay = value; }   // gan vao Toggle (Dynamic bool)

    public void PlaySong(int index)                              // gan vao nut bai hat, tham so = so thu tu bai
    {
        if (index < 0 || index >= songs.Length) return;
        currentIndex = index;
        player.autoPlay = autoPlay;
        player.StartSong(songs[index].resourcePath);
        Show(playPanel);
    }

    public void Replay() { PlaySong(currentIndex); }
    public void NextSong() { PlaySong((currentIndex + 1) % songs.Length); }

    // ===== Khi bai ket thuc =====
    void OnSongFinished()
    {
        string title = songs[currentIndex].title;
        int total = player.Hits + player.Wrong + player.Misses;
        if (resultTitleText) resultTitleText.text = title;
        if (resultScoreText) resultScoreText.text = autoPlay ? "Tu choi" : player.Score.ToString();
        if (resultDetailText)
            resultDetailText.text = autoPlay ? "" : "Dung: " + player.Hits + "\nSai: " + player.Wrong + "\nBo lo: " + player.Misses;

        if (!autoPlay) SaveHistory(title, player.Score);
        if (historyText) historyText.text = LoadHistory();
        Show(resultPanel);
    }

    // ===== Lich su diem (luu trong may) =====
    const string HistoryKey = "history";
    const int MaxHistory = 5;

    void SaveHistory(string title, int score)
    {
        string line = title + "  " + System.DateTime.Now.ToString("dd/MM HH:mm") + "  " + score;
        string old = PlayerPrefs.GetString(HistoryKey, "");
        var list = new System.Collections.Generic.List<string>();
        list.Add(line);
        if (old.Length > 0) list.AddRange(old.Split('\n'));
        if (list.Count > MaxHistory) list.RemoveRange(MaxHistory, list.Count - MaxHistory);
        PlayerPrefs.SetString(HistoryKey, string.Join("\n", list));
        PlayerPrefs.Save();
    }

    string LoadHistory() { return PlayerPrefs.GetString(HistoryKey, ""); }
}
