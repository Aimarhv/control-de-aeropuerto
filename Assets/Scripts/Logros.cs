using System;
using UnityEngine;

// =====================================================================
// LOGROS: se guardan en el ordenador (PlayerPrefs) y se ven en el menu de inicio.
// Al conseguir uno sale un aviso arriba a la derecha.
// Los textos estan en español y se traducen con Loc (tabla en Textos.cs).
// =====================================================================
public static class Logros
{
    public struct Logro { public string id, name, desc; }

    public static readonly Logro[] All =
    {
        new Logro { id = "primer_dia",   name = "Primer día",          desc = "Termina tu primer turno." },
        new Logro { id = "ojo_halcon",   name = "Ojo de halcón",       desc = "Termina un día sin ningún error." },
        new Logro { id = "imparable",    name = "Imparable",           desc = "Consigue una racha de 5 aciertos seguidos." },
        new Logro { id = "cara_a_cara",  name = "Cara a cara",         desc = "Detén a un impostor que no se parece a su foto." },
        new Logro { id = "se_busca",     name = "Se busca",            desc = "Captura al fugitivo del cartel SE BUSCA." },
        new Logro { id = "rayos_x",      name = "Rayos X",             desc = "Encuentra un objeto prohibido en el escáner." },
        new Logro { id = "incorruptible",name = "Incorruptible",       desc = "Detén a alguien que intenta sobornarte." },
        new Logro { id = "tentacion",    name = "Tentación",           desc = "Acepta un sobre con dinero." },
        new Logro { id = "abuelo",       name = "Medicina a tiempo",   desc = "Consigue que el abuelo se cure." },
        new Logro { id = "ascendido",    name = "Ascendido",           desc = "Completa los 5 días." },
        new Logro { id = "empleado",     name = "Empleado del mes",    desc = "Completa los 5 días sin errores y sin sobres." },
        new Logro { id = "investigado",  name = "Cuentas pendientes",  desc = "Acaba investigado por Asuntos Internos." },
        new Logro { id = "adicto",       name = "Adicto al trabajo",   desc = "Llega al día 8 en el modo infinito." },
        new Logro { id = "inspeccion",   name = "Sin pestañear",       desc = "Acierta los 3 pasajeros de una inspección sorpresa." },
        new Logro { id = "al_dia",       name = "Al día",              desc = "Deniega a alguien cuyo vuelo se ha cancelado." },
    };

    public static event Action<Logro> Unlocked;

    public static bool Has(string id) => PlayerPrefs.GetInt("logro_" + id, 0) == 1;

    public static int Count()
    {
        int n = 0;
        foreach (var l in All) if (Has(l.id)) n++;
        return n;
    }

    public static void Unlock(string id)
    {
        if (Has(id)) return;
        PlayerPrefs.SetInt("logro_" + id, 1);
        PlayerPrefs.Save();
        foreach (var l in All) if (l.id == id) { Unlocked?.Invoke(l); break; }
    }
}
