using System.Collections.Generic;
using UnityEngine;
using Vuforia;

// Lay anh tu camera cua Vuforia (Vuforia dang giu camera nen khong mo camera lan nua).
// Thu lan luot cac dinh dang RGBA8888 -> RGB888 -> GRAYSCALE, dung cai dau tien duoc chap nhan.
public class VuforiaFrameSource : MonoBehaviour
{
    public float maxFps = 30f;
    public bool flipVertical = true;     // Vuforia tra anh tu tren xuong; Unity can duoi len tren

    public Texture2D Latest { get; private set; }
    public int FrameId { get; private set; }

    static readonly Vuforia.PixelFormat[] tryOrder =
        { Vuforia.PixelFormat.RGBA8888, Vuforia.PixelFormat.RGB888, Vuforia.PixelFormat.GRAYSCALE };

    bool registered;
    Vuforia.PixelFormat fmt;
    int srcBpp;          // byte moi diem anh trong bo dem Vuforia
    int dstBpp;          // byte moi diem anh trong Texture2D (4 = RGBA32, 3 = RGB24)
    float nextGrab;
    float nextRegister;
    byte[] buf;
    readonly HashSet<string> logged = new HashSet<string>();

    void Log(string msg)
    {
        if (logged.Add(msg)) Debug.LogWarning("VuforiaFrameSource: " + msg);
    }

    bool TryRegister(CameraDevice cam)
    {
        foreach (var f in tryOrder)
        {
            bool ok = cam.SetFrameFormat(f, true);
            if (!ok) { Log("SetFrameFormat(" + f + ") = false"); continue; }
            fmt = f;
            srcBpp = f == Vuforia.PixelFormat.RGBA8888 ? 4 : (f == Vuforia.PixelFormat.RGB888 ? 3 : 1);
            dstBpp = f == Vuforia.PixelFormat.RGBA8888 ? 4 : 3;
            Debug.Log("VuforiaFrameSource: dung dinh dang " + f);
            return true;
        }
        return false;
    }

    void Update()
    {
        if (Time.unscaledTime < nextGrab) return;
        if (VuforiaBehaviour.Instance == null) { Log("chua co VuforiaBehaviour.Instance"); return; }

        try
        {
            var cam = VuforiaBehaviour.Instance.CameraDevice;
            if (cam == null) { Log("CameraDevice = null"); return; }

            if (!registered)
            {
                if (Time.unscaledTime < nextRegister) return;
                nextRegister = Time.unscaledTime + 1f;          // thu lai moi giay
                registered = TryRegister(cam);
                if (!registered) return;
            }

            Vuforia.Image img = cam.GetCameraImage(fmt);
            if (img == null) { Log("GetCameraImage tra ve null (chua co khung hinh)"); return; }
            byte[] px = img.Pixels;
            if (px == null || px.Length == 0) { Log("img.Pixels rong"); return; }

            int w = img.Width, h = img.Height;
            int stride = img.BufferWidth > 0 ? img.BufferWidth : w;   // so diem anh moi hang trong bo dem
            if (px.Length < (h - 1) * stride * srcBpp + w * srcBpp)
            { Log("kich thuoc bo dem khong khop: " + px.Length + " w=" + w + " h=" + h + " stride=" + stride); return; }

            if (Latest == null || Latest.width != w || Latest.height != h)
            {
                Latest = new Texture2D(w, h, dstBpp == 4 ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
                buf = new byte[w * h * dstBpp];
                Debug.Log("VuforiaFrameSource: anh camera " + w + "x" + h + " (" + fmt + ")");
            }

            int dstRow = w * dstBpp;
            for (int y = 0; y < h; y++)
            {
                int srcOff = (flipVertical ? (h - 1 - y) : y) * stride * srcBpp;
                int dstOff = y * dstRow;
                if (srcBpp == dstBpp)
                    System.Buffer.BlockCopy(px, srcOff, buf, dstOff, dstRow);
                else    // GRAYSCALE -> RGB24
                    for (int x = 0; x < w; x++)
                    {
                        byte g = px[srcOff + x];
                        int o = dstOff + x * 3;
                        buf[o] = g; buf[o + 1] = g; buf[o + 2] = g;
                    }
            }
            Latest.SetPixelData(buf, 0);
            Latest.Apply(false);
            FrameId++;
            nextGrab = Time.unscaledTime + 1f / maxFps;
        }
        catch (System.Exception e)
        {
            Log("loi: " + e.Message);
        }
    }
}
