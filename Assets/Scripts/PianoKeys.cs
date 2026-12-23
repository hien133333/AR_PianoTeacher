using System;
using UnityEngine;

public class PianoKeys : MonoBehaviour
{
    [Header("Bố cục (mét, theo toạ độ của ImageTarget)")]
    public float startX = -0.1226f;
    public float keyWidth = 0.0189f;
    public float zCenter = 0f;
    public float keyLength = 0.069f;
    public float keyThickness = 0.004f;
    public Color keyColor = new Color(0.2f, 0.7f, 1f, 0.35f);

    public Action<int> OnKeyPressed;   // SongPlayer đăng ký vào đây

    static readonly float[] freqs = {
        261.63f, 293.66f, 329.63f, 349.23f, 392.00f, 440.00f, 493.88f,
        523.25f, 587.33f, 659.25f, 698.46f, 783.99f, 880.00f, 987.77f };

    GameObject[] keys;
    AudioClip[] clips;
    float[] flash;
    AudioSource src;
    Transform[] labels;
    static readonly string[] KeyNames = { "C4","D4","E4","F4","G4","A4","B4","C5","D5","E5","F5","G5","A5","B5" };

    void Start()
    {
        src = gameObject.AddComponent<AudioSource>();
        keys = new GameObject[freqs.Length];
        clips = new AudioClip[freqs.Length];
        flash = new float[freqs.Length];
        labels = new Transform[freqs.Length];
        Shader sh = Shader.Find("Sprites/Default");
        for (int i = 0; i < freqs.Length; i++)
        {
            clips[i] = MakeTone(freqs[i], 0.6f);
            var k = GameObject.CreatePrimitive(PrimitiveType.Cube);
            k.name = "Key_" + i;
            k.transform.SetParent(transform, false);
            k.GetComponent<Renderer>().material = new Material(sh);
            keys[i] = k;
            var lab = new GameObject("KeyLabel_" + i);
            lab.transform.SetParent(transform, false);
            var tm = lab.AddComponent<TMPro.TextMeshPro>();
            tm.text = KeyNames[i];
            tm.alignment = TMPro.TextAlignmentOptions.Center;
            tm.fontStyle = TMPro.FontStyles.Bold;
            tm.color = new Color(0.1f, 0.15f, 0.4f, 1f);
            tm.fontSize = 36;
            tm.ForceMeshUpdate();
            float pw = Mathf.Max(tm.GetPreferredValues().x, 0.0001f);
            lab.transform.localScale = Vector3.one * (keyWidth * 0.6f / pw);
            lab.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            labels[i] = lab.transform;
        }
    }

    void Update()
    {
        for (int i = 0; i < keys.Length; i++)
        {
            var t = keys[i].transform;
            t.localPosition = new Vector3(startX + i * keyWidth, keyThickness / 2f, zCenter);
            t.localScale = new Vector3(keyWidth * 0.92f, keyThickness, keyLength);
            if (labels != null && labels[i] != null)
                 labels[i].localPosition = new Vector3(startX + i * keyWidth, keyThickness * 1.3f, zCenter - keyLength * 0.32f);
            flash[i] = Mathf.Max(0, flash[i] - Time.deltaTime);
            Color c = keyColor;
            if (flash[i] > 0) c = new Color(1f, 0.8f, 0.2f, 0.8f);
            keys[i].GetComponent<Renderer>().material.color = c;
        }

        if (!Input.GetMouseButtonDown(0)) return;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.name.StartsWith("Key_"))
            PressKey(int.Parse(hit.collider.name.Substring(4)));
    }

    // Bam phim so i: chuot hoac ngon tay deu goi ham nay
    public void PressKey(int i)
    {
        if (clips == null || i < 0 || i >= clips.Length) return;
        src.PlayOneShot(clips[i]);
        flash[i] = 0.2f;
        if (OnKeyPressed != null) OnKeyPressed(i);
    }

    public void Flash(int i) { if (i >= 0 && i < flash.Length) flash[i] = 0.2f; }
    public AudioClip GetClip(int i) { return clips[i]; }

    AudioClip MakeTone(float freq, float seconds)
    {
        int rate = 44100, n = (int)(rate * seconds);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float env = 1f - (float)i / n;
            d[i] = Mathf.Sin(2 * Mathf.PI * freq * i / rate) * 0.5f * env;
        }
        var c = AudioClip.Create("tone" + freq, n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }
}
