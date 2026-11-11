using UnityEngine;

public class PianoKeys : MonoBehaviour
{
    [Header("Bố cục (mét, theo toạ độ của ImageTarget)")]
    public float startX = -0.1226f;   // tâm của phím đầu tiên
    public float keyWidth = 0.0189f;  // bề rộng mỗi phím
    public float zCenter = 0f;        // dịch lên/xuống theo chiều dọc marker
    public float keyLength = 0.069f;  // chiều dài phím
    public float keyThickness = 0.004f;
    public Color keyColor = new Color(0.2f, 0.7f, 1f, 0.35f);

    static readonly float[] freqs = {
        261.63f, 293.66f, 329.63f, 349.23f, 392.00f, 440.00f, 493.88f,
        523.25f, 587.33f, 659.25f, 698.46f, 783.99f, 880.00f, 987.77f };

    GameObject[] keys;
    AudioClip[] clips;
    float[] flash;
    AudioSource src;

    void Start()
    {
        src = gameObject.AddComponent<AudioSource>();
        keys = new GameObject[freqs.Length];
        clips = new AudioClip[freqs.Length];
        flash = new float[freqs.Length];
        Shader sh = Shader.Find("Sprites/Default"); // hỗ trợ độ trong suốt, dùng được cả URP lẫn Built-in
        for (int i = 0; i < freqs.Length; i++)
        {
            clips[i] = MakeTone(freqs[i], 0.6f);
            var k = GameObject.CreatePrimitive(PrimitiveType.Cube);
            k.name = "Key_" + i;
            k.transform.SetParent(transform, false);
            k.GetComponent<Renderer>().material = new Material(sh);
            keys[i] = k;
        }
    }

    void Update()
    {
        // Cập nhật bố cục mỗi khung hình để bạn chỉnh số ngay lúc Play
        for (int i = 0; i < keys.Length; i++)
        {
            var t = keys[i].transform;
            t.localPosition = new Vector3(startX + i * keyWidth, keyThickness / 2f, zCenter);
            t.localScale = new Vector3(keyWidth * 0.92f, keyThickness, keyLength);
            flash[i] = Mathf.Max(0, flash[i] - Time.deltaTime);
            var c = keyColor;
            if (flash[i] > 0) c = new Color(1f, 0.8f, 0.2f, 0.8f);
            keys[i].GetComponent<Renderer>().material.color = c;
        }

        if (!Input.GetMouseButtonDown(0)) return;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.name.StartsWith("Key_"))
        {
            int i = int.Parse(hit.collider.name.Substring(4));
            src.PlayOneShot(clips[i]);
            flash[i] = 0.2f;
        }
    }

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