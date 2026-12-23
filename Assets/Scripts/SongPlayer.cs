using System.Collections.Generic;
using UnityEngine;

[System.Serializable] public class NoteEvent { public int p; public float t; public float d; }
[System.Serializable] public class Song { public string title; public int level; public float bpm; public NoteEvent[] notes; }

public class SongPlayer : MonoBehaviour
{
    [Header("Cài đặt nốt rơi")]
    public float speed = 0.03f;        // mét/giây trên tờ giấy
    public float fallTime = 2f;        // nốt xuất hiện trước giờ chạm phím bao nhiêu giây
    public float countdown = 3f;       // đếm ngược trước khi bài bắt đầu
    public bool comeFromTop = true;    // nếu nốt rơi từ phía dưới thì bỏ tích
    public bool autoPlay = true;       // true: app tự chơi, false: bạn bấm phím
    public float perfectWindow = 0.1f;
    public float goodWindow = 0.3f;
    public Color noteColor = new Color(0.1f, 0.4f, 1f, 0.9f);
    [Header("Debug")]
    public bool keyboardShortcuts = true;   // phim 1/2/3, A, Esc
    public bool showDebugGUI = false;       // chu OnGUI cu (tat khi da co UI that)

    // Thong tin cho GameManager / UI
    public event System.Action OnSongFinished;
    public int Score { get { return score; } }
    public int Hits { get { return hits; } }
    public int Wrong { get { return wrong; } }
    public int Misses { get { return misses; } }
    public string Message { get { return message; } }
    public bool IsPlaying { get { return state == State.Playing; } }
    public string SongTitle { get { return song != null ? song.title : ""; } }
    public int Bpm { get { return song != null ? Mathf.RoundToInt(song.bpm) : 0; } }
    public float TimeLeft { get { return state == State.Playing ? Mathf.Max(0f, lastEnd - Mathf.Max(0f, SongTime())) : 0f; } }
    public int CountdownLeft { get { return state == State.Playing ? Mathf.Max(0, Mathf.CeilToInt(-SongTime())) : 0; } }

    class NoteRun { public NoteEvent n; public float onset, length; public bool spawned, judged, flashed; public GameObject go; }
    enum State { Idle, Playing, Finished }

    State state = State.Idle;
    PianoKeys keys;
    Song song;
    List<NoteRun> notes = new List<NoteRun>();
    double songStartDsp;
    float secPerBeat, lastEnd;
    AudioSource[] pool;
    int poolIdx, score, hits, misses, wrong;
    Material noteMat;
    string message = "";
    static readonly string[] KeyNames = { "C4","D4","E4","F4","G4","A4","B4","C5","D5","E5","F5","G5","A5","B5" };

    void Start()
    {
        keys = GetComponent<PianoKeys>();
        keys.OnKeyPressed += HandleKeyPress;
        pool = new AudioSource[16];
        for (int i = 0; i < pool.Length; i++)
        {
            var go = new GameObject("NoteAudio_" + i);
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            pool[i] = a;
        }
        noteMat = new Material(Shader.Find("Sprites/Default"));
        noteMat.color = noteColor;
    }

    float SongTime() { return (float)(AudioSettings.dspTime - songStartDsp); }

    void Update()
    {
        if (keyboardShortcuts)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) StartSong("Songs/twinkle");
            if (Input.GetKeyDown(KeyCode.Alpha2)) StartSong("Songs/ode_to_joy");
            if (Input.GetKeyDown(KeyCode.Alpha3)) StartSong("Songs/jingle_bells");
            if (Input.GetKeyDown(KeyCode.A)) autoPlay = !autoPlay;
            if (Input.GetKeyDown(KeyCode.Escape)) StopSong();
        }
        if (state != State.Playing) return;

        float ts = SongTime();
        float s = comeFromTop ? 1f : -1f;
        float hitZ = keys.zCenter;

        foreach (var r in notes)
        {
            float dt = r.onset - ts;
            if (!r.spawned && dt <= fallTime) Spawn(r);
            if (r.go != null)
            {
                float zFront = hitZ + s * dt * speed;
                float x = keys.startX + r.n.p * keys.keyWidth;
                r.go.transform.localPosition = new Vector3(x, keys.keyThickness * 1.5f, zFront + s * r.length / 2f);
            }
            if (autoPlay && !r.flashed && ts >= r.onset) { r.flashed = true; r.judged = true; keys.Flash(r.n.p); }
            if (!autoPlay && !r.judged && ts > r.onset + goodWindow) { r.judged = true; misses++; }
            if (r.go != null && ts > r.onset + r.n.d * secPerBeat + 0.3f) { Destroy(r.go); r.go = null; }
        }
        if (ts > lastEnd)
        {
            state = State.Finished;
            if (OnSongFinished != null) OnSongFinished();
        }
    }

    void Spawn(NoteRun r)
    {
        r.spawned = true;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Note_" + r.n.p;
        Destroy(go.GetComponent<Collider>());      // để nốt không chặn việc bấm phím
        go.transform.SetParent(transform, false);
        go.transform.localScale = new Vector3(keys.keyWidth * 0.8f, keys.keyThickness, r.length);
        go.GetComponent<Renderer>().sharedMaterial = noteMat;
        r.go = go;
                // Nhãn tên phím nằm phẳng trên khối rơi
        var lab = new GameObject("Label");
        lab.transform.SetParent(go.transform, false);
        var tm = lab.AddComponent<TMPro.TextMeshPro>();
        int pi = Mathf.Clamp(r.n.p, 0, KeyNames.Length - 1);
        tm.text = KeyNames[pi];
        tm.alignment = TMPro.TextAlignmentOptions.Center;
        tm.fontStyle = TMPro.FontStyles.Bold;
        tm.color = Color.white;
        tm.fontSize = 36;
        tm.ForceMeshUpdate();
        float pw = Mathf.Max(tm.GetPreferredValues().x, 0.0001f);
        float k = keys.keyWidth * 0.7f / pw;          // thu cho vừa bề ngang phím
        Vector3 ps = go.transform.localScale;          // bù tỉ lệ của khối cha
        lab.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // nằm phẳng, hướng lên
        lab.transform.localScale = new Vector3(k / ps.x, k / ps.z, k / ps.y);
        lab.transform.localPosition = new Vector3(0f, 0.5f + keys.keyThickness * 0.3f / ps.y, 0f);
        if (autoPlay)
        {
            var a = pool[poolIdx++ % pool.Length];
            a.Stop();
            a.clip = keys.GetClip(r.n.p);
            a.PlayScheduled(songStartDsp + r.onset);   // phát đúng thời điểm theo đồng hồ âm thanh
        }
    }

    public void StartSong(string path)
    {
        StopSong();
        TextAsset ta = Resources.Load<TextAsset>(path);
        if (ta == null) { message = "Khong tim thay " + path; return; }
        song = JsonUtility.FromJson<Song>(ta.text);
        secPerBeat = 60f / song.bpm;
        float last = 0;
        foreach (var n in song.notes)
        {
            var r = new NoteRun { n = n, onset = n.t * secPerBeat };
            r.length = Mathf.Max(n.d * secPerBeat * speed, 0.008f);
            notes.Add(r);
            last = Mathf.Max(last, r.onset + n.d * secPerBeat);
        }
        lastEnd = last + 1.5f;
        score = hits = misses = wrong = 0;
        songStartDsp = AudioSettings.dspTime + countdown;
        state = State.Playing;
        message = "";
    }

    public void StopSong()
    {
        foreach (var r in notes) if (r.go != null) Destroy(r.go);
        notes.Clear();
        if (pool != null) foreach (var a in pool) a.Stop();
        state = State.Idle;
    }

    void HandleKeyPress(int key)
{
    if (state != State.Playing || autoPlay) return;
    float ts = SongTime();

    // nốt sớm nhất chưa chấm của cả bài
    NoteRun head = null;
    foreach (var r in notes)
        if (!r.judged && (head == null || r.onset < head.onset)) head = r;

    if (head != null && head.n.p == key && Mathf.Abs(head.onset - ts) <= goodWindow)
    {
        head.judged = true; hits++;
        bool perfect = Mathf.Abs(head.onset - ts) <= perfectWindow;
        score += perfect ? 100 : 50;
        message = perfect ? "Perfect!" : "Good";
    }
    else { wrong++; message = "Sai phim"; }
}
    void OnGUI()
    {
        if (!showDebugGUI) return;
        var st = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        st.normal.textColor = Color.white;
        GUI.Label(new Rect(10, 10, 1200, 30), "1/2/3: chon bai | A: tu choi " + (autoPlay ? "BAT" : "TAT") + " | Esc: dung", st);
        if (state == State.Playing)
        {
            float ts = SongTime();
            string head = ts < 0 ? "Bat dau sau " + Mathf.CeilToInt(-ts) : song.title;
            string stat = autoPlay ? " (tu choi)" : "  Diem: " + score + "  Dung: " + hits + "  Sai: " + wrong + "  Bo lo: " + misses;
            GUI.Label(new Rect(10, 44, 1200, 30), head + stat, st);
        }
        else if (state == State.Finished)
            GUI.Label(new Rect(10, 44, 1200, 30), "Xong. Diem: " + score + "  Dung: " + hits + "  Sai: " + wrong + "  Bo lo: " + misses, st);
        GUI.Label(new Rect(10, 78, 1200, 30), message, st);
    }
}
