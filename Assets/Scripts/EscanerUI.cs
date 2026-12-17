using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Pantalla grande del escaner de equipaje (rayos X).
// La imagen la calcula RayosXImagen (como un escaner real). Encima van unas zonas
// invisibles, una por objeto, para poder tocarlos y marcarlos en rojo.
// Filtros: 1 COLOR · 2 METAL · 3 ORGANICO · 4 B/N
[RequireComponent(typeof(UIDocument))]
public class EscanerUI : MonoBehaviour
{
    public static EscanerUI Instance { get; private set; }

    VisualElement root, layer, image, plate, items;
    Label lState, lBanned, lHint, lBag;
    Button bPass, bSearch;
    Button[] filters;

    RayosXImagen.Scan scan;
    Texture2D tex;
    int filter;
    readonly List<(VisualElement el, string kind)> hits = new List<(VisualElement, string)>();
    readonly HashSet<VisualElement> marked = new HashSet<VisualElement>();
    Coroutine scanning;

    public bool Open { get; private set; }
    public bool Ready { get; private set; }    // la imagen ya ha terminado de pasar
    public Texture2D Texture => tex;           // para ponerla tambien en los monitores 3D

    void Awake() { Instance = this; }

    void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        if (root == null || root.Q("escaner") == null) return;
        layer = root.Q("escaner");
        image = root.Q("esc-imagen");
        plate = root.Q("esc-placa");
        items = root.Q("esc-objetos");
        lState = root.Q<Label>("esc-estado");
        lBanned = root.Q<Label>("esc-prohibidos");
        lHint = root.Q<Label>("esc-pista");
        lBag = root.Q<Label>("esc-bulto-nombre");
        bPass = root.Q<Button>("esc-pasar");
        bSearch = root.Q<Button>("esc-registrar");
        bPass.clicked += () => SecurityGame.Instance.XrayDecision(0);
        bSearch.clicked += () => SecurityGame.Instance.XrayDecision(1);
        filters = new[] { root.Q<Button>("esc-f-color"), root.Q<Button>("esc-f-metal"), root.Q<Button>("esc-f-org"), root.Q<Button>("esc-f-bn") };
        for (int i = 0; i < filters.Length; i++) { int f = i; filters[i].clicked += () => SetFilter(f); }
    }

    // Calcula la imagen de un bulto (se hace antes de abrir la pantalla, para los monitores 3D)
    public void Prepare(Traveler t, int variant)
    {
        if (tex == null)
        {
            tex = new Texture2D(RayosXImagen.W, RayosXImagen.H, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
        }
        scan = RayosXImagen.Build(variant, t.maleta, t.docNum.GetHashCode());
        filter = 0;
        RayosXImagen.Paint(scan, 0, tex);
    }

    // ---------- Abrir / cerrar ----------
    public void Show(Traveler t, int day, int variant)
    {
        Open = true;
        Ready = false;
        if (scan == null) Prepare(t, variant);
        lBanned.text = TravelerGen.TextoProhibidos(day);
        lBag.text = Loc.T(BagBuilder.Names[variant % BagBuilder.Variants]) + " · " + (t.nombre + " " + t.apellido1).ToUpper();
        Hint(Loc.T("Toca un objeto para marcarlo (+5 € si es lo prohibido). Filtros: 1 COLOR · 2 METAL · 3 ORGÁNICO · 4 B/N"), false);
        plate.style.backgroundImage = new StyleBackground(tex);
        SetFilter(0);
        MakeHits();
        bPass.SetEnabled(false);
        bSearch.SetEnabled(false);
        layer.RemoveFromClassList("oculto");
        if (scanning != null) StopCoroutine(scanning);
        scanning = StartCoroutine(Scan());
    }

    public void Hide()
    {
        Open = false;
        Ready = false;
        scan = null;
        layer.RemoveFromClassList("escaner--visible");
        StartCoroutine(HideLater());
    }

    IEnumerator HideLater()
    {
        yield return new WaitForSecondsRealtime(0.3f);
        if (!Open) layer.AddToClassList("oculto");
    }

    // La imagen entra por la derecha mientras la maleta cruza la maquina
    IEnumerator Scan()
    {
        image.RemoveFromClassList("esc-imagen--dentro");
        lState.text = Loc.T("ESCANEANDO...");
        lState.RemoveFromClassList("esc-estado--listo");
        yield return new WaitForSecondsRealtime(0.05f);
        layer.AddToClassList("escaner--visible");
        image.AddToClassList("esc-imagen--dentro");
        yield return new WaitForSeconds(2.4f);
        lState.text = Loc.T("IMAGEN LISTA");
        lState.AddToClassList("esc-estado--listo");
        bPass.SetEnabled(true);
        bSearch.SetEnabled(true);
        Ready = true;
    }

    // 0 = color, 1 = solo metal, 2 = solo organico, 3 = blanco y negro
    public void SetFilter(int f)
    {
        if (scan != null && f != filter) RayosXImagen.Paint(scan, f, tex);
        filter = f;
        plate.MarkDirtyRepaint();
        for (int i = 0; i < filters.Length; i++) filters[i].EnableInClassList("esc-filtro--on", i == f);
    }

    public void Hint(string text, bool strong)
    {
        lHint.text = text;
        lHint.EnableInClassList("esc-pista--fuerte", strong);
    }

    // ¿Ha marcado el objeto prohibido?
    public bool MarkedDanger(string item)
    {
        if (item == null) return false;
        foreach (var h in hits) if (h.kind == item && marked.Contains(h.el)) return true;
        return false;
    }

    // ---------- Zonas para tocar los objetos ----------
    void MakeHits()
    {
        items.Clear();
        hits.Clear();
        marked.Clear();
        // Las grandes primero: asi las pequenas quedan encima y se pueden tocar
        var list = new List<RayosXImagen.Item>(scan.items);
        list.Sort((a, b) => (b.size.x * b.size.y).CompareTo(a.size.x * a.size.y));
        foreach (var it in list)
        {
            var e = new VisualElement();
            e.AddToClassList("rx-zona");
            e.style.left = it.center.x - it.size.x * 0.5f;
            e.style.top = it.center.y - it.size.y * 0.5f;
            e.style.width = it.size.x;
            e.style.height = it.size.y;
            e.style.rotate = new Rotate(new Angle(it.angle, AngleUnit.Degree));
            e.RegisterCallback<PointerDownEvent>(_ =>
            {
                if (!Ready) return;
                if (marked.Contains(e)) { marked.Remove(e); e.RemoveFromClassList("rx-zona--marcada"); }
                else { marked.Add(e); e.AddToClassList("rx-zona--marcada"); }
                if (AirportAudio.Instance) AirportAudio.Instance.Click();
            });
            items.Add(e);
            hits.Add((e, it.kind));
        }
    }
}
