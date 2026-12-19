using System;
using Unity.InferenceEngine;
using Unity.Mathematics;
using UnityEngine;

// Nhan dien ban tay (MediaPipe BlazeHand) -> dau ngon tay nam tren phim nao -> bam phim.
public class HandKeyInput : MonoBehaviour
{
    [Header("Model (keo tu Assets/Models va Assets/Data)")]
    public ModelAsset handDetector;
    public ModelAsset handLandmarker;
    public TextAsset anchorsCSV;
    public float scoreThreshold = 0.5f;

    [Header("Nguon anh va ban phim")]
    public VuforiaFrameSource frameSource;
    public PianoKeys piano;

    [Header("Bam phim")]
    public int[] fingertips = { 8 };      // 8 = dau ngon tro, 12 = ngon giua, 4 = ngon cai
    public float dwellTime = 0.15f;       // ngon nam tren phim bao lau thi tinh la bam

    [Header("Can chinh toa do (neu cham do lech khoi ngon tay)")]
    public bool mirrorX = false;
    public bool flipY = false;
    public Vector2 viewportScale = Vector2.one;
    public Vector2 viewportOffset = Vector2.zero;
    public bool coverFit = true;          // Vuforia phong anh camera kieu "cover" (cat bot), bu lai cho khop

    [Header("Debug")]
    public bool showDebug = true;

    const int KeyCount = 14;
    const int k_NumAnchors = 2016;
    const int k_NumKeypoints = 21;
    const int detectorInputSize = 192;
    const int landmarkerInputSize = 224;

    float[,] m_Anchors;
    Worker m_HandDetectorWorker;
    Worker m_HandLandmarkerWorker;
    Tensor<float> m_DetectorInput;
    Tensor<float> m_LandmarkerInput;
    Awaitable m_DetectAwaitable;
    bool m_Destroyed;

    bool m_HasHand;
    readonly Vector2[] m_Landmarks = new Vector2[k_NumKeypoints];   // toa do 0..1 trong anh camera (goc duoi trai)
    readonly float[] m_Dwell = new float[KeyCount];
    readonly bool[] m_Latched = new bool[KeyCount];
    readonly bool[] m_Covered = new bool[KeyCount];
    int m_LastFrame = -1;
    int m_DetectCount;
    float m_FpsTimer, m_Fps;
    int m_CurrentKey = -1;

    public async void Start()
    {
        if (handDetector == null || handLandmarker == null || anchorsCSV == null || frameSource == null || piano == null)
        {
            Debug.LogError("HandKeyInput: chua keo du cac o trong Inspector.");
            return;
        }

        m_Anchors = BlazeUtils.LoadAnchors(anchorsCSV.text, k_NumAnchors);

        var handDetectorModel = ModelLoader.Load(handDetector);
        var graph = new FunctionalGraph();
        var input = graph.AddInput(handDetectorModel, 0);
        var outputs = Functional.Forward(handDetectorModel, input);
        var boxes = outputs[0];   // (1, 2016, 18)
        var scores = outputs[1];  // (1, 2016, 1)
        var idx_scores_boxes = BlazeUtils.ArgMaxFiltering(boxes, scores);
        handDetectorModel = graph.Compile(idx_scores_boxes.Item1, idx_scores_boxes.Item2, idx_scores_boxes.Item3);
        m_HandDetectorWorker = new Worker(handDetectorModel, BackendType.GPUCompute);

        var handLandmarkerModel = ModelLoader.Load(handLandmarker);
        m_HandLandmarkerWorker = new Worker(handLandmarkerModel, BackendType.GPUCompute);

        m_DetectorInput = new Tensor<float>(new TensorShape(1, detectorInputSize, detectorInputSize, 3));
        m_LandmarkerInput = new Tensor<float>(new TensorShape(1, landmarkerInputSize, landmarkerInputSize, 3));

        while (!m_Destroyed)
        {
            try
            {
                var tex = frameSource.Latest;
                if (tex != null && frameSource.FrameId != m_LastFrame)
                {
                    m_LastFrame = frameSource.FrameId;
                    m_DetectAwaitable = Detect(tex);
                    await m_DetectAwaitable;
                }
                else
                {
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        m_HandDetectorWorker.Dispose();
        m_HandLandmarkerWorker.Dispose();
        m_DetectorInput.Dispose();
        m_LandmarkerInput.Dispose();
    }

    void OnDestroy()
    {
        m_Destroyed = true;
        if (m_DetectAwaitable != null) m_DetectAwaitable.Cancel();
    }

    // ===== Nhan dien (lay tu code mau cua Unity, chi doi phan ket qua) =====
    async Awaitable Detect(Texture texture)
    {
        float texW = texture.width;
        float texH = texture.height;
        var size = Mathf.Max(texture.width, texture.height);

        var scale = size / (float)detectorInputSize;
        var M = BlazeUtils.mul(BlazeUtils.TranslationMatrix(0.5f * (new Vector2(texture.width, texture.height) + new Vector2(-size, size))), BlazeUtils.ScaleMatrix(new Vector2(scale, -scale)));
        BlazeUtils.SampleImageAffine(texture, m_DetectorInput, M);

        m_HandDetectorWorker.Schedule(m_DetectorInput);

        var outputIdxAwaitable = (m_HandDetectorWorker.PeekOutput(0) as Tensor<int>).ReadbackAndCloneAsync();
        var outputScoreAwaitable = (m_HandDetectorWorker.PeekOutput(1) as Tensor<float>).ReadbackAndCloneAsync();
        var outputBoxAwaitable = (m_HandDetectorWorker.PeekOutput(2) as Tensor<float>).ReadbackAndCloneAsync();

        using var outputIdx = await outputIdxAwaitable;
        using var outputScore = await outputScoreAwaitable;
        using var outputBox = await outputBoxAwaitable;

        m_DetectCount++;
        var scorePassesThreshold = outputScore[0] >= scoreThreshold;
        if (!scorePassesThreshold)
        {
            m_HasHand = false;
            return;
        }

        var idx = outputIdx[0];
        var anchorPosition = detectorInputSize * new float2(m_Anchors[idx, 0], m_Anchors[idx, 1]);

        var boxCentre_TensorSpace = anchorPosition + new float2(outputBox[0, 0, 0], outputBox[0, 0, 1]);
        var boxSize_TensorSpace = math.max(outputBox[0, 0, 2], outputBox[0, 0, 3]);

        var kp0_TensorSpace = anchorPosition + new float2(outputBox[0, 0, 4 + 2 * 0 + 0], outputBox[0, 0, 4 + 2 * 0 + 1]);
        var kp2_TensorSpace = anchorPosition + new float2(outputBox[0, 0, 4 + 2 * 2 + 0], outputBox[0, 0, 4 + 2 * 2 + 1]);
        var delta_TensorSpace = kp2_TensorSpace - kp0_TensorSpace;
        var up_TensorSpace = delta_TensorSpace / math.length(delta_TensorSpace);
        var theta = math.atan2(delta_TensorSpace.y, delta_TensorSpace.x);
        var rotation = 0.5f * Mathf.PI - theta;
        boxCentre_TensorSpace += 0.5f * boxSize_TensorSpace * up_TensorSpace;
        boxSize_TensorSpace *= 2.6f;

        var origin2 = new float2(0.5f * landmarkerInputSize, 0.5f * landmarkerInputSize);
        var scale2 = boxSize_TensorSpace / landmarkerInputSize;
        var M2 = BlazeUtils.mul(M, BlazeUtils.mul(BlazeUtils.mul(BlazeUtils.mul(BlazeUtils.TranslationMatrix(boxCentre_TensorSpace), BlazeUtils.ScaleMatrix(new float2(scale2, -scale2))), BlazeUtils.RotationMatrix(rotation)), BlazeUtils.TranslationMatrix(-origin2)));
        BlazeUtils.SampleImageAffine(texture, m_LandmarkerInput, M2);

        m_HandLandmarkerWorker.Schedule(m_LandmarkerInput);

        var landmarksAwaitable = (m_HandLandmarkerWorker.PeekOutput("Identity") as Tensor<float>).ReadbackAndCloneAsync();
        using var landmarks = await landmarksAwaitable;

        for (var i = 0; i < k_NumKeypoints; i++)
        {
            var p = BlazeUtils.mul(M2, new float2(landmarks[3 * i + 0], landmarks[3 * i + 1]));
            m_Landmarks[i] = new Vector2(p.x / texW, p.y / texH);
        }
        m_HasHand = true;
    }

    // ===== Tu dau ngon tay den phim =====
    Vector2 ToViewport(Vector2 uv)
    {
        float x = mirrorX ? 1f - uv.x : uv.x;
        float y = flipY ? 1f - uv.y : uv.y;
        if (coverFit && frameSource != null && frameSource.Latest != null && Screen.height > 0)
        {
            float ia = (float)frameSource.Latest.width / frameSource.Latest.height;   // ti le anh camera
            float sa = (float)Screen.width / Screen.height;                            // ti le man hinh
            if (sa > ia) y = (y - 0.5f) * (sa / ia) + 0.5f;      // man hinh rong hon: anh bi cat tren/duoi
            else x = (x - 0.5f) * (ia / sa) + 0.5f;              // man hinh hep hon: anh bi cat trai/phai
        }
        return new Vector2(x * viewportScale.x + viewportOffset.x, y * viewportScale.y + viewportOffset.y);
    }

    void Update()
    {
        m_FpsTimer += Time.unscaledDeltaTime;
        if (m_FpsTimer >= 1f) { m_Fps = m_DetectCount / m_FpsTimer; m_DetectCount = 0; m_FpsTimer = 0f; }

        if (piano == null) return;
        var cam = Camera.main;
        if (cam == null) return;

        Array.Clear(m_Covered, 0, m_Covered.Length);
        m_CurrentKey = -1;
        if (m_HasHand)
        {
            foreach (int t in fingertips)
            {
                if (t < 0 || t >= k_NumKeypoints) continue;
                int k = KeyAt(cam, ToViewport(m_Landmarks[t]));
                if (k >= 0) { m_Covered[k] = true; if (m_CurrentKey < 0) m_CurrentKey = k; }
            }
        }

        for (int i = 0; i < KeyCount; i++)
        {
            if (m_Covered[i])
            {
                m_Dwell[i] += Time.deltaTime;
                if (m_Dwell[i] >= dwellTime && !m_Latched[i])
                {
                    m_Latched[i] = true;
                    piano.PressKey(i);
                }
            }
            else
            {
                m_Dwell[i] = 0f;
                m_Latched[i] = false;
            }
        }
    }

    int KeyAt(Camera cam, Vector2 vp)
    {
        Transform t = piano.transform;
        float z0 = piano.zCenter - piano.keyLength / 2f;
        float z1 = piano.zCenter + piano.keyLength / 2f;
        float y = piano.keyThickness;
        for (int i = 0; i < KeyCount; i++)
        {
            float cx = piano.startX + i * piano.keyWidth;
            float x0 = cx - piano.keyWidth / 2f;
            float x1 = cx + piano.keyWidth / 2f;
            Vector3 a = cam.WorldToViewportPoint(t.TransformPoint(new Vector3(x0, y, z0)));
            Vector3 b = cam.WorldToViewportPoint(t.TransformPoint(new Vector3(x1, y, z0)));
            Vector3 c = cam.WorldToViewportPoint(t.TransformPoint(new Vector3(x1, y, z1)));
            Vector3 d = cam.WorldToViewportPoint(t.TransformPoint(new Vector3(x0, y, z1)));
            if (a.z <= 0 || b.z <= 0 || c.z <= 0 || d.z <= 0) continue;
            if (InQuad(vp, a, b, c, d)) return i;
        }
        return -1;
    }

    static float Cross(Vector2 a, Vector2 b, Vector2 p)
    {
        return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }

    static bool InQuad(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        float s1 = Cross(a, b, p), s2 = Cross(b, c, p), s3 = Cross(c, d, p), s4 = Cross(d, a, p);
        bool neg = s1 < 0 || s2 < 0 || s3 < 0 || s4 < 0;
        bool pos = s1 > 0 || s2 > 0 || s3 > 0 || s4 > 0;
        return !(neg && pos);
    }

    void OnGUI()
    {
        if (!showDebug) return;
        var st = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        st.normal.textColor = Color.yellow;
        GUI.Label(new Rect(10, Screen.height - 40, 1200, 30),
            "Tay: " + (m_HasHand ? "co" : "khong") + "   Khung/giay: " + m_Fps.ToString("0") +
            "   Phim: " + (m_CurrentKey >= 0 ? m_CurrentKey.ToString() : "-"), st);
        if (!m_HasHand) return;

        var old = GUI.color;
        for (int i = 0; i < k_NumKeypoints; i++)
        {
            Vector2 vp = ToViewport(m_Landmarks[i]);
            bool tip = Array.IndexOf(fingertips, i) >= 0;
            GUI.color = tip ? Color.red : Color.green;
            float s = tip ? 16f : 8f;
            float px = vp.x * Screen.width;
            float py = (1f - vp.y) * Screen.height;
            GUI.DrawTexture(new Rect(px - s / 2f, py - s / 2f, s, s), Texture2D.whiteTexture);
        }
        GUI.color = old;
    }
}
