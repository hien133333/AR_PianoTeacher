using UnityEngine;
using UnityEngine.UI;

// Gan vao object chua 14 nut phim tren man hinh (theo thu tu trai -> phai).
// Cham vao phim tren man hinh = bam phim do (giong ngon tay tren to giay).
public class KeyButtons : MonoBehaviour
{
    public PianoKeys piano;     // keo ImageTarget vao day

    void Start()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Button b = transform.GetChild(i).GetComponent<Button>();
            if (b == null) continue;
            int idx = i;
            b.onClick.AddListener(() => { if (piano != null) piano.PressKey(idx); });
        }
    }
}
