using UnityEngine;

// Mantiene la textura de la fuente en el material del texto 3D.
// Las fuentes dinamicas rehacen su textura cuando aparecen letras nuevas.
[RequireComponent(typeof(TextMesh))]
public class WorldText : MonoBehaviour
{
    TextMesh tm;
    Renderer rend;

    void Awake()
    {
        tm = GetComponent<TextMesh>();
        rend = GetComponent<Renderer>();
        Font.textureRebuilt += OnRebuilt;
    }

    void OnDestroy() { Font.textureRebuilt -= OnRebuilt; }

    void Start() { Refresh(); }

    void OnRebuilt(Font f) { if (tm != null && f == tm.font) Refresh(); }

    // Pide las letras que usa el texto y copia la textura actual
    public void Refresh()
    {
        if (tm == null || tm.font == null) return;
        tm.font.RequestCharactersInTexture(tm.text, tm.fontSize, tm.fontStyle);
        rend.material.mainTexture = tm.font.material.mainTexture;
    }
}
