using System.Collections.Generic;
using System.Globalization;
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
    public GameObject guidePanel;           // man Huong dan (co the de trong)

    [Header("Game")]
    public SongPlayer player;               // SongPlayer tren ImageTarget
    public SongEntry[] songs;               // dien 3 bai trong Inspector

    [Header("Man hinh Play")]
    public TMP_Text hudText;                // (cu, co the de trong)
    public TMP_Text playScoreText;          // so diem
    public TMP_Text playTitleText;          // ten bai
    public TMP_Text playBpmText;            // 80 BPM
    public TMP_Text playTimeText;           // thoi gian con lai mm:ss
    public TMP_Text playMessageText;        // Perfect / Good / Sai ...

    [Header("Man hinh Ket qua")]
    public TMP_Text resultTitleText;        // ten bai
    public TMP_Text resultScoreText;        // tong diem
    public TMP_Text resultCorrectText;
    public TMP_Text resultWrongText;
    public TMP_Text resultMissedText;
    public TMP_Text resultDetailText;       // (cu, co the de trong)
    public TMP_Text historyText;            // (cu, co the de trong)

    [Header("Lich su (3 hang)")]
    public TMP_Text[] historyNameTexts;
    public TMP_Text[] historyDateTexts;
    public TMP_Text[] historyScoreTexts;

    int currentIndex = -1;
    bool autoPlay = false;

    void Start()
    {
        if (player != null)
        {
            player.keyboardShortcuts = false;
            player.showDebugGUI = false;
            player.OnSongFinished += OnSongFinished;
        }
        ShowHome();
    }

    void Update()
    {
        if (playPanel == null || !playPanel.activeSelf) return;
        if (player == null || !player.IsPlaying) return;

        int cd = player.CountdownLeft;
        if (playScoreText) playScoreText.text = autoPlay ? "-" : player.Score.ToString();
        if (playTitleText) playTitleText.text = player.SongTitle.ToUpper();
        if (playBpmText) playBpmText.text = player.Bpm + " BPM";
        if (playTimeText)
        {
            int t = Mathf.CeilToInt(player.TimeLeft);
            playTimeText.text = (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
        }
        if (playMessageText) playMessageText.text = cd > 0 ? "Bat dau sau " + cd : (autoPlay ? "Tu choi" : player.Message);

        if (hudText)
        {
            string head = cd > 0 ? "Bat dau sau " + cd : player.SongTitle;
            hudText.text = autoPlay ? head + "\n(tu choi)" : head + "\nDiem: " + player.Score + "   " + player.Message;
        }
    }

    void Show(GameObject p)
    {
        if (homePanel) homePanel.SetActive(p == homePanel);
        if (levelsPanel) levelsPanel.SetActive(p == levelsPanel);
        if (playPanel) playPanel.SetActive(p == playPanel);
        if (resultPanel) resultPanel.SetActive(p == resultPanel);
        if (guidePanel) guidePanel.SetActive(p == guidePanel);
    }

    // ===== Cac ham nay gan vao OnClick cua nut =====
    public void ShowHome() { if (player != null) player.StopSong(); Show(homePanel); }
    public void ShowGuide() { if (player != null) player.StopSong(); Show(guidePanel); }
    public void ShowLevels() { if (player != null) player.StopSong(); Show(levelsPanel); }
    public void SetAutoPlay(bool value) { autoPlay = value; }

    public void PlaySong(int index)
    {
        if (index < 0 || index >= songs.Length) return;
        currentIndex = index;
        if (player != null)
        {
            player.autoPlay = autoPlay;
            player.StartSong(songs[index].resourcePath);
        }
        else if (hudText != null) hudText.text = "UI test: " + songs[index].title;
        if (playTitleText) playTitleText.text = songs[index].title.ToUpper();
        if (playScoreText) playScoreText.text = "0";
        if (playMessageText) playMessageText.text = "";
        Show(playPanel);
    }

    public void Replay() { PlaySong(currentIndex < 0 ? 0 : currentIndex); }
    public void NextSong() { PlaySong(currentIndex < 0 ? 0 : (currentIndex + 1) % songs.Length); }

    // Nut "Nhat ky tien do" o man hinh Home: hien ket qua gan nhat va lich su
    public void ShowHistory()
    {
        string[] last = PlayerPrefs.GetString(LastKey, "").Split('|');
        if (last.Length == 5)
            FillResult(last[0], ToInt(last[1]), ToInt(last[2]), ToInt(last[3]), ToInt(last[4]), false);
        else
            FillResult("", 0, 0, 0, 0, false);
        FillHistory();
        Show(resultPanel);
    }

    // Nut thu (tuy chon): hien man hinh ket qua voi so lieu mau
    public void ShowSampleResult()
    {
        FillResult(songs.Length > 0 ? songs[0].title : "Bai mau", 850, 12, 2, 1, false);
        FillHistory();
        Show(resultPanel);
    }

    // ===== Khi bai ket thuc =====
    void OnSongFinished()
    {
        string title = songs[currentIndex].title;
        FillResult(title, player.Score, player.Hits, player.Wrong, player.Misses, autoPlay);
        if (!autoPlay) SaveResult(title, player.Score, player.Hits, player.Wrong, player.Misses);
        FillHistory();
        Show(resultPanel);
    }

    void FillResult(string title, int score, int hits, int wrong, int misses, bool auto)
    {
        if (resultTitleText) resultTitleText.text = title;
        if (resultScoreText) resultScoreText.text = auto ? "-" : score.ToString();
        if (resultCorrectText) resultCorrectText.text = auto ? "-" : hits.ToString();
        if (resultWrongText) resultWrongText.text = auto ? "-" : wrong.ToString();
        if (resultMissedText) resultMissedText.text = auto ? "-" : misses.ToString();
        if (resultDetailText)
            resultDetailText.text = auto ? "" : "Dung: " + hits + "\nSai: " + wrong + "\nBo lo: " + misses;
    }

    // ===== Lich su diem (luu trong may) =====
    const string HistoryKey = "history2";
    const string LastKey = "lastResult";
    const int MaxHistory = 5;

    static int ToInt(string s) { int v; return int.TryParse(s, out v) ? v : 0; }

    void SaveResult(string title, int score, int hits, int wrong, int misses)
    {
        string date = System.DateTime.Now.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        var list = new List<string>();
        list.Add(title + "|" + date + "|" + score);
        string old = PlayerPrefs.GetString(HistoryKey, "");
        if (old.Length > 0) list.AddRange(old.Split('\n'));
        if (list.Count > MaxHistory) list.RemoveRange(MaxHistory, list.Count - MaxHistory);
        PlayerPrefs.SetString(HistoryKey, string.Join("\n", list.ToArray()));
        PlayerPrefs.SetString(LastKey, title + "|" + score + "|" + hits + "|" + wrong + "|" + misses);
        PlayerPrefs.Save();
    }

    void FillHistory()
    {
        string raw = PlayerPrefs.GetString(HistoryKey, "");
        string[] lines = raw.Length > 0 ? raw.Split('\n') : new string[0];
        int rows = Mathf.Max(historyNameTexts != null ? historyNameTexts.Length : 0, 0);
        for (int i = 0; i < rows; i++)
        {
            string name = "", date = "", score = "";
            if (i < lines.Length)
            {
                string[] p = lines[i].Split('|');
                if (p.Length == 3) { name = p[0]; date = p[1]; score = p[2]; }
            }
            if (historyNameTexts != null && i < historyNameTexts.Length && historyNameTexts[i]) historyNameTexts[i].text = name;
            if (historyDateTexts != null && i < historyDateTexts.Length && historyDateTexts[i]) historyDateTexts[i].text = date;
            if (historyScoreTexts != null && i < historyScoreTexts.Length && historyScoreTexts[i]) historyScoreTexts[i].text = score;
        }
        if (historyText) historyText.text = raw.Replace("|", "  ");
    }
}
