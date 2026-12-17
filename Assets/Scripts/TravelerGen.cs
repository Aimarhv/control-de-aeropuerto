using System;
using System.Collections.Generic;
using UnityEngine;

// Que puede tener mal un pasajero
public enum Flaw { None, Expired, NameMismatch, WrongDate, FlightNotListed, PhotoMismatch, BadDocNumber, NoVisa, VisaExpired, Contraband, Wanted, FlightCancelled }

// Aspecto de una persona (la real o la de la foto)
[Serializable]
public struct Look
{
    public Color skin, hair, coat, pants;
    public bool glasses, hat, beard, bald, female;
    public float height;
}

// Todos los datos de un pasajero
public class Traveler
{
    public string nombre, apellido1, apellido2, sexo, nacionalidad, docNum, frase;
    public DateTime nacimiento, caduca, bpFecha;
    public string bpNombre, vuelo, destino, puerta, asiento;
    public Look real, foto;
    public Flaw flaw;
    public bool visado;                 // trae visado (solo los extranjeros)
    public DateTime visaCaduca;
    public List<string> maleta = new List<string>();   // lo que se ve en los rayos X
    public string peligro;              // objeto prohibido en el equipaje (null = equipaje limpio)
    public int bulto;                   // 0 maleta con ruedas, 1 mochila, 2 bolsa de deporte, 3 maletin
    public Color bultoColor;
    public int soborno;                 // dinero que te ofrece para que le dejes pasar (0 = nada)
    public int modelo = -1, fotoModelo = -1;   // personaje de Mixamo real y el de la foto (-1 = muneco de piezas)

    public bool Extranjero => nacionalidad != "ESPAÑA";
    // Fallos graves: hay que DETENER (denegar tambien vale, pero sin extra)
    public bool Grave => flaw == Flaw.PhotoMismatch || flaw == Flaw.BadDocNumber || flaw == Flaw.Contraband || flaw == Flaw.Wanted || soborno > 0;

    public string Apellidos => apellido1 + " " + apellido2;

    // Respuestas a las preguntas (se generan junto al pasajero)
    public string respNacimiento, respDestino, respMotivo;
}

// Genera pasajeros al azar segun las normas del dia
public static class TravelerGen
{
    static readonly string[] Hombres = { "Carlos", "Javier", "Luis", "Miguel", "Pablo", "Andres", "Diego", "Sergio", "Hugo", "Mario", "Ivan", "Raul", "Adrian", "Jorge", "Marc", "Iker",
                                         "Unai", "Asier", "Mikel", "Jon", "Daniel", "Alvaro", "Ruben", "Oscar", "Victor", "Hector", "Pierre", "Lukas", "Marco", "Tomas", "Omar", "Youssef" };
    static readonly string[] Mujeres = { "Lucia", "Marta", "Elena", "Sara", "Paula", "Laura", "Ana", "Irene", "Carmen", "Nerea", "Julia", "Alba", "Claudia", "Ainhoa", "Noa", "Sofia",
                                         "Maialen", "Leire", "Amaia", "Miren", "Cristina", "Raquel", "Patricia", "Silvia", "Camille", "Anna", "Giulia", "Ines", "Beatriz", "Fatima", "Yasmin", "Emma" };
    static readonly string[] Apellidos = { "Garcia", "Lopez", "Martin", "Sanchez", "Perez", "Gomez", "Ruiz", "Diaz", "Moreno", "Alonso", "Navarro", "Torres", "Romero", "Vidal", "Ortega", "Iglesias", "Castro", "Etxeberria", "Aguirre", "Molina",
                                           "Fernandez", "Gonzalez", "Rodriguez", "Hernandez", "Jimenez", "Blanco", "Serrano", "Ramos", "Gil", "Marin", "Delgado", "Cabrera",
                                           "Arrieta", "Goikoetxea", "Uriarte", "Zubizarreta", "Larrañaga", "Olano", "Ibarra", "Mendizabal" };
    static readonly string[] Paises = { "ESPAÑA", "FRANCIA", "PORTUGAL", "ITALIA", "ALEMANIA", "MEXICO", "ARGENTINA" };
    static readonly (string code, string dest)[] Vuelos =
    {
        ("SL 2041", "ROMA"), ("SL 1180", "PARIS"), ("SL 3307", "LONDRES"), ("SL 0915", "LISBOA"), ("SL 4420", "BERLIN"),
        ("SL 5532", "AMSTERDAM"), ("SL 6011", "NUEVA YORK"), ("SL 2278", "CANCUN"), ("SL 7106", "TENERIFE"), ("SL 3390", "DUBLIN"),
    };
    static readonly string[] FrasesNormales =
    {
        "Buenos dias. Aqui tiene.", "Hola, voy con un poco de prisa...", "Buenas. Mis papeles.", "Que madrugon, eh?",
        "Aqui tiene, agente.", "Buenos dias, todo en orden espero.", "Hola! Es mi primera vez en avion.", "Tome, por favor."
    };
    static readonly string[] FrasesSoborno =
    {
        "Mire... dentro del pasaporte hay {0} €. Olvidemos los detalles, ¿vale?",
        "Tengo prisa. Le dejo {0} € si no mira mucho los papeles.",
        "Seguro que {0} € le vienen bien. Nadie tiene por qué enterarse.",
    };
    static readonly string[] FrasesImpostor = { "Eh... si, soy yo. Me he cortado el pelo.", "Esa foto es antigua...", "Tenga. No me mire tanto.", "Soy yo, de verdad." };

    static readonly Color[] Pieles = { new Color(0.96f, 0.82f, 0.7f), new Color(0.88f, 0.7f, 0.55f), new Color(0.72f, 0.52f, 0.36f), new Color(0.5f, 0.34f, 0.22f), new Color(0.34f, 0.22f, 0.14f) };
    static readonly Color[] Pelos = { new Color(0.08f, 0.06f, 0.05f), new Color(0.3f, 0.18f, 0.1f), new Color(0.85f, 0.7f, 0.35f), new Color(0.6f, 0.22f, 0.1f), new Color(0.65f, 0.65f, 0.65f) };
    static readonly Color[] Abrigos = { new Color(0.15f, 0.2f, 0.35f), new Color(0.5f, 0.12f, 0.12f), new Color(0.2f, 0.35f, 0.25f), new Color(0.7f, 0.6f, 0.4f), new Color(0.2f, 0.2f, 0.22f), new Color(0.75f, 0.75f, 0.78f), new Color(0.45f, 0.3f, 0.55f), new Color(0.85f, 0.5f, 0.15f) };
    static readonly Color[] Pantalones = { new Color(0.12f, 0.14f, 0.2f), new Color(0.1f, 0.1f, 0.1f), new Color(0.35f, 0.3f, 0.25f), new Color(0.25f, 0.3f, 0.4f) };

    static readonly string[] Normales = { "ropa", "ropa", "vaqueros", "portatil", "libro", "botella", "movil", "zapatos", "neceser", "paraguas", "secador", "llaves", "auriculares", "camara", "cartera", "cargador" };
    static readonly Color[] ColoresBulto =
    {
        new Color(0.08f, 0.14f, 0.3f), new Color(0.06f, 0.06f, 0.07f), new Color(0.55f, 0.1f, 0.12f), new Color(0.1f, 0.42f, 0.45f),
        new Color(0.75f, 0.55f, 0.12f), new Color(0.45f, 0.47f, 0.5f), new Color(0.7f, 0.35f, 0.5f), new Color(0.3f, 0.36f, 0.18f),
        new Color(0.4f, 0.25f, 0.13f), new Color(0.85f, 0.85f, 0.83f),
    };

    // ---------- Escaner de equipaje (desde el dia 1) ----------
    public const int DiaEscaner = 1;

    // Objetos prohibidos que pueden aparecer cada dia: ARMAS y SUSTANCIAS ILEGALES
    public static string[] ProhibidosDia(int day)
    {
        if (day < DiaEscaner) return new string[0];
        if (day <= 2) return new[] { "pistola", "cuchillo", "droga" };
        if (day == 3) return new[] { "pistola", "cuchillo", "droga", "municion", "bolsitas" };
        return new[] { "pistola", "cuchillo", "droga", "municion", "bolsitas", "doble fondo" };
    }

    public static bool EsArma(string item) => item == "pistola" || item == "cuchillo" || item == "municion";

    // Todo lo prohibido es grave: hay que REGISTRAR y el guardia se lo lleva
    public static bool PeligroGrave(string item) => item != null;

    public static string NombreObjeto(string item)
    {
        switch (item)
        {
            case "pistola": return Loc.T("una pistola");
            case "cuchillo": return Loc.T("un cuchillo");
            case "municion": return Loc.T("una caja de munición");
            case "droga": return Loc.T("un paquete de droga");
            case "bolsitas": return Loc.T("bolsitas de droga");
            case "doble fondo": return Loc.T("droga escondida en un doble fondo");
            default: return item;
        }
    }

    // Texto para la pantalla del escaner
    public static string TextoProhibidos(int day)
    {
        if (day < DiaEscaner) return "";
        string t = Loc.T("ARMAS: pistolas, cuchillos") + (day >= 3 ? Loc.T(", munición") : "") + "\n";
        t += Loc.T("DROGAS: paquetes") + (day >= 3 ? Loc.T(", bolsitas") : "") + (day >= 4 ? Loc.T(", dobles fondos") : "");
        return t;
    }

    public const string Letras = "TRWAGMYFPDXBNJZSQVHLCKE";

    // Vuelos que salen hoy (5)
    public static List<(string code, string dest)> FlightsForDay(System.Random r)
    {
        var all = new List<(string, string)>(Vuelos);
        var list = new List<(string, string)>();
        for (int i = 0; i < 5; i++) { int k = r.Next(all.Count); list.Add(all[k]); all.RemoveAt(k); }
        return list;
    }

    // Normas de cada dia (se van sumando)
    public static List<string> RulesForDay(int day)
    {
        var r = new List<string>
        {
            "El documento no puede estar caducado.",
            "El nombre de la tarjeta debe coincidir con el documento.",
            "La tarjeta de embarque debe ser para hoy.",
        };
        if (day >= 2) r.Add("Mira el VUELO de la tarjeta de embarque: tiene que estar en SALIDAS DE HOY (aquí abajo). Si no está, DENEGAR.");
        if (day >= 3)
        {
            r.Add("La persona tiene que ser la de la foto (pelo, gafas, barba).");
            r.Add("El numero de documento son 8 cifras y una letra.");
        }
        if (day >= 4) r.Add("Extranjeros (no ESPAÑA): visado en vigor.");
        if (day >= 4) r.Add("Si llega la persona del cartel SE BUSCA: DETENER.");
        if (day >= DiaEscaner) r.Add("ESCÁNER: si en el equipaje hay ARMAS o DROGAS, REGISTRAR (R).");
        return r;
    }

    public static List<string> NewRulesForDay(int day)
    {
        if (day == 1) return RulesForDay(1);
        if (day == 2) return new List<string>
        {
            "NUEVO: Mira el VUELO de la tarjeta de embarque: tiene que estar en SALIDAS DE HOY (aquí abajo). Si no está, DENEGAR.",
        };
        if (day == 3) return new List<string>
        {
            "NUEVO: Hay impostores. La persona tiene que ser la de la foto.",
            "NUEVO: El numero de documento son 8 cifras y una letra.",
            "NUEVO: Puedes DETENER (G) a impostores y a quien traiga papeles falsos. +10 € extra.",
            "PISTA: PREGUNTA (Q) la fecha de nacimiento. Los impostores suelen equivocarse.",
            "NUEVO (escáner): también MUNICIÓN (balas en una cajita) y BOLSITAS de droga. Usa el filtro ORGÁNICO (3).",
        };
        if (day > 5) return new List<string>
        {
            "MODO INFINITO: todas las normas a la vez, más pasajeros y menos tiempo.",
            "Un día perfecto te perdona un error.",
        };
        if (day == 4) return new List<string>
        {
            "NUEVO: Los extranjeros (no ESPAÑA) necesitan un visado en vigor.",
            "NUEVO: Mira el cartel SE BUSCA del portapapeles. Si esa persona llega a la ventanilla, DETENER (+30 €). Sus papeles estarán en regla.",
            "NUEVO (escáner): DOBLES FONDOS. Una franja oscura pegada al fondo de la maleta es droga escondida.",
        };
        return new List<string>
        {
            "ÚLTIMO DÍA DE PRUEBA: todas las normas a la vez.",
            "En el escáner: METAL (2) para las armas y ORGÁNICO (3) para las drogas.",
        };
    }

    static Flaw[] FlawsForDay(int day)
    {
        if (day == 1) return new[] { Flaw.Expired, Flaw.NameMismatch, Flaw.WrongDate };
        if (day == 2) return new[] { Flaw.Expired, Flaw.NameMismatch, Flaw.WrongDate, Flaw.FlightNotListed, Flaw.FlightNotListed };
        if (day > 5) day = 5;
        if (day == 3) return new[] { Flaw.Expired, Flaw.NameMismatch, Flaw.WrongDate, Flaw.FlightNotListed, Flaw.PhotoMismatch, Flaw.PhotoMismatch, Flaw.BadDocNumber };
        if (day == 4) return new[] { Flaw.Expired, Flaw.NameMismatch, Flaw.WrongDate, Flaw.FlightNotListed, Flaw.PhotoMismatch, Flaw.BadDocNumber, Flaw.NoVisa, Flaw.NoVisa, Flaw.VisaExpired };
        // (las armas ya no se miran en la ventanilla: van al escaner de equipaje)
        return new[] { Flaw.Expired, Flaw.NameMismatch, Flaw.WrongDate, Flaw.FlightNotListed, Flaw.PhotoMismatch, Flaw.BadDocNumber, Flaw.BadDocNumber, Flaw.NoVisa, Flaw.VisaExpired };
    }

    public static string Reason(Flaw f)
    {
        switch (f)
        {
            case Flaw.Expired: return Loc.T("El documento estaba caducado.");
            case Flaw.NameMismatch: return Loc.T("El nombre de la tarjeta no coincidia con el documento.");
            case Flaw.WrongDate: return Loc.T("La tarjeta de embarque no era para hoy.");
            case Flaw.FlightNotListed: return Loc.T("Ese vuelo no salia hoy.");
            case Flaw.PhotoMismatch: return Loc.T("Era un impostor: no se parecia a la foto.");
            case Flaw.BadDocNumber: return Loc.T("El numero de documento era falso.");
            case Flaw.NoVisa: return Loc.T("Era extranjero y no traia visado.");
            case Flaw.VisaExpired: return Loc.T("El visado estaba caducado.");
            case Flaw.Contraband: return Loc.T("Llevaba un arma en la maleta.");
            case Flaw.Wanted: return Loc.T("Era la persona del cartel SE BUSCA.");
            case Flaw.FlightCancelled: return Loc.T("Su vuelo estaba CANCELADO.");
            default: return Loc.T("Todo estaba en regla.");
        }
    }

    // Lista de pasajeros de un dia: mas o menos la mitad con algo mal
    public static List<Traveler> MakeDay(int day, int count, DateTime today, List<(string code, string dest)> flights, System.Random r, IList<CharacterModel> models = null)
    {
        var list = new List<Traveler>();
        var flaws = FlawsForDay(day);
        // Cada dia hay mas gente con algo mal (35% el dia 1, hasta 65%)
        float share = Mathf.Min(0.35f + 0.06f * (day - 1), 0.65f);
        int bad = Mathf.Clamp(Mathf.RoundToInt(count * share), 2, count - 2);
        var isBad = new bool[count];
        for (int i = 0; i < bad; i++)
        {
            int k;
            do { k = r.Next(count); } while (isBad[k]);
            isBad[k] = true;
        }
        // Personajes de Mixamo: cada pasajero del dia uno distinto (si hay suficientes)
        var order = new List<int>();
        if (models != null && models.Count > 0)
            while (order.Count < count)
            {
                var batch = new List<int>();
                for (int i = 0; i < models.Count; i++) batch.Add(i);
                for (int i = 0; i < batch.Count; i++) { int k = r.Next(batch.Count); (batch[i], batch[k]) = (batch[k], batch[i]); }
                order.AddRange(batch);
            }

        for (int i = 0; i < count; i++)
        {
            var flaw = isBad[i] ? flaws[r.Next(flaws.Length)] : Flaw.None;
            int m = order.Count > 0 ? order[i] : -1;
            // Para un impostor hace falta otro personaje del mismo sexo
            if (flaw == Flaw.PhotoMismatch && m >= 0 && OtherSameSex(models, m, r) < 0) flaw = Flaw.BadDocNumber;
            var t = Make(today, flights, r, flaw, m >= 0 ? models[m].female : (bool?)null, day);
            if (m >= 0)
            {
                t.modelo = m;
                t.fotoModelo = flaw == Flaw.PhotoMismatch ? OtherSameSex(models, m, r) : m;
            }
            list.Add(t);
        }

        // Desde el dia 4: un fugitivo con los papeles en regla (casi siempre aparece)
        if (day >= 4 && r.NextDouble() < 0.8)
        {
            var clean = list.FindAll(x => x.flaw == Flaw.None);
            if (clean.Count > 1)
            {
                var w = clean[r.Next(clean.Count)];
                w.flaw = Flaw.Wanted;
                Answers(w, r);   // ahora miente
                w.frase = Loc.T("Buenos días... ¿Hay algún problema? Tengo un poco de prisa.");
            }
        }

        // Desde el dia 2, alguien con papeles mal te ofrece un sobre
        if (day >= 2)
        {
            var candidates = list.FindAll(t => t.flaw != Flaw.None && !t.Grave);
            if (candidates.Count > 0)
            {
                var b = candidates[r.Next(candidates.Count)];
                b.soborno = 10 * r.Next(2, 6);   // 20-50 €
                b.frase = Loc.F(FrasesSoborno[r.Next(FrasesSoborno.Length)], b.soborno);
            }
        }

        // Escaner: algunos llevan algo prohibido en la maleta (al menos uno con los papeles en regla)
        var banned = ProhibidosDia(day);
        if (banned.Length > 0)
        {
            float chance = Mathf.Min(0.18f + 0.04f * (day - DiaEscaner), 0.34f);
            foreach (var t in list)
                if (r.NextDouble() < chance) Arm(t, banned, r);
            var clean = list.FindAll(t => t.flaw == Flaw.None && t.soborno == 0);
            if (!list.Exists(t => t.peligro != null && t.flaw == Flaw.None) && clean.Count > 0)
                Arm(clean[r.Next(clean.Count)], banned, r);
        }
        return list;
    }

    // Tutorial: solo 3 pasajeros para practicar
    //   1) todo en regla (para ver el escaner)   2) DNI caducado (hay que DENEGAR)
    //   3) papeles en regla, pero lleva algo prohibido en el equipaje (hay que REGISTRAR)
    public static List<Traveler> MakeTutorial(DateTime today, List<(string code, string dest)> flights, System.Random r, IList<CharacterModel> models = null)
    {
        var list = MakeDay(1, 3, today, flights, r, models);   // asi cada uno tiene su personaje
        for (int i = 0; i < list.Count; i++)
        {
            int m = list[i].modelo;
            var t = Make(today, flights, r, i == 1 ? Flaw.Expired : Flaw.None, m >= 0 && models != null ? models[m].female : (bool?)null, 1);
            t.modelo = m;
            t.fotoModelo = m;
            list[i] = t;
        }
        Arm(list[2], new[] { "pistola", "droga" }, r);
        return list;
    }

    // Mete un objeto prohibido en la maleta (y a veces el pasajero disimula)
    static void Arm(Traveler t, string[] banned, System.Random r)
    {
        t.peligro = banned[r.Next(banned.Length)];
        t.maleta.Insert(r.Next(t.maleta.Count + 1), t.peligro);
        while (t.maleta.Count > 6) t.maleta.Remove(t.maleta.Find(x => x != t.peligro));   // caben 6 cosas
        if (PeligroGrave(t.peligro) && r.NextDouble() < 0.5)
            t.respMotivo = Loc.T("Negocios. No hace falta que mire la maleta.");
    }

    // Cartel SE BUSCA: si el fugitivo viene hoy, es el; si no, un desconocido
    public static Traveler WantedPoster(List<Traveler> day, System.Random r, IList<CharacterModel> models, DateTime today, List<(string code, string dest)> flights)
    {
        var w = day.Find(x => x.flaw == Flaw.Wanted);
        if (w != null) return w;
        var fake = Make(today, flights, r, Flaw.None);
        if (models != null && models.Count > 0)
        {
            // Mejor una cara que no venga hoy, para no liar
            var free = new List<int>();
            bool woman = fake.sexo == "M";
            for (int i = 0; i < models.Count; i++)
                if (models[i].female == woman && !day.Exists(x => x.modelo == i)) free.Add(i);
            if (free.Count == 0)
                for (int i = 0; i < models.Count; i++) if (models[i].female == woman) free.Add(i);
            fake.modelo = free.Count > 0 ? free[r.Next(free.Count)] : r.Next(models.Count);
            fake.fotoModelo = fake.modelo;
        }
        return fake;
    }

    static int OtherSameSex(IList<CharacterModel> models, int m, System.Random r)
    {
        var options = new List<int>();
        for (int i = 0; i < models.Count; i++) if (i != m && models[i].female == models[m].female) options.Add(i);
        return options.Count == 0 ? -1 : options[r.Next(options.Count)];
    }

    static Traveler Make(DateTime today, List<(string code, string dest)> flights, System.Random r, Flaw flaw, bool? forceFemale = null, int day = 1)
    {
        bool subtle = day >= 3 && r.NextDouble() < 0.25 + 0.1 * day;   // fallos dificiles de ver
        var t = new Traveler { flaw = flaw };
        bool female = forceFemale ?? r.NextDouble() < 0.5;
        t.sexo = female ? "M" : "H";
        t.nombre = female ? Mujeres[r.Next(Mujeres.Length)] : Hombres[r.Next(Hombres.Length)];
        t.apellido1 = Apellidos[r.Next(Apellidos.Length)];
        t.apellido2 = Apellidos[r.Next(Apellidos.Length)];
        t.nacionalidad = Paises[r.Next(Paises.Length)];
        t.nacimiento = today.AddYears(-r.Next(19, 75)).AddDays(-r.Next(365));
        t.caduca = today.AddDays(r.Next(40, 3000));

        int n = r.Next(10000000, 99999999);
        t.docNum = n.ToString() + Letras[n % 23];

        var f = flights[r.Next(flights.Count)];
        t.vuelo = f.code;
        t.destino = f.dest;
        t.bpFecha = today;
        t.bpNombre = (t.apellido1 + "/" + t.nombre).ToUpper();
        t.puerta = "A" + r.Next(1, 21);
        t.asiento = r.Next(1, 32) + "" + "ABCDEF"[r.Next(6)];

        // Aspecto real
        var look = new Look
        {
            female = female,
            skin = Pieles[r.Next(Pieles.Length)],
            hair = Pelos[r.Next(Pelos.Length)],
            coat = Abrigos[r.Next(Abrigos.Length)],
            pants = Pantalones[r.Next(Pantalones.Length)],
            glasses = r.NextDouble() < 0.3,
            hat = r.NextDouble() < 0.15,
            beard = !female && r.NextDouble() < 0.3,
            bald = !female && r.NextDouble() < 0.12,
            height = 0.92f + (float)r.NextDouble() * 0.16f,
        };
        t.real = look;
        t.foto = look;
        t.frase = Loc.T(FrasesNormales[r.Next(FrasesNormales.Length)]);
        t.bulto = r.Next(4);
        t.bultoColor = ColoresBulto[r.Next(ColoresBulto.Length)];

        // Visado para los extranjeros
        if (flaw == Flaw.NoVisa || flaw == Flaw.VisaExpired)
            while (t.nacionalidad == "ESPAÑA") t.nacionalidad = Paises[r.Next(Paises.Length)];
        t.visado = t.Extranjero;
        t.visaCaduca = today.AddDays(r.Next(20, 400));

        // Maleta: 3 a 5 cosas normales
        int items = r.Next(3, 6);
        for (int i = 0; i < items; i++) t.maleta.Add(Normales[r.Next(Normales.Length)]);

        // Lo que tiene mal
        switch (flaw)
        {
            case Flaw.NoVisa:
                t.visado = false;
                t.frase = Loc.T("Vengo de turismo. ¿Visado? Nadie me dijo nada...");
                break;
            case Flaw.VisaExpired:
                t.visaCaduca = today.AddDays(-r.Next(2, 300));
                break;
            case Flaw.Contraband:
                t.maleta.Insert(r.Next(t.maleta.Count + 1), r.NextDouble() < 0.5 ? "pistola" : "cuchillo");
                t.frase = Loc.T("Solo llevo ropa, de verdad. Nada raro.");
                break;
            case Flaw.Expired:
                t.caduca = today.AddDays(subtle ? -r.Next(1, 4) : -r.Next(3, 900));
                break;
            case Flaw.NameMismatch:
                string otro = female ? Mujeres[r.Next(Mujeres.Length)] : Hombres[r.Next(Hombres.Length)];
                if (otro == t.nombre) otro = t.nombre.Substring(0, t.nombre.Length - 1) + (t.nombre.EndsWith("a") ? "o" : "a");
                t.bpNombre = r.NextDouble() < 0.5
                    ? (t.apellido1 + "/" + otro).ToUpper()
                    : (Apellidos[r.Next(Apellidos.Length)] + "/" + t.nombre).ToUpper();
                if (t.bpNombre == (t.apellido1 + "/" + t.nombre).ToUpper()) t.bpNombre = (t.apellido2 + "X/" + t.nombre).ToUpper();
                if (subtle) t.bpNombre = (Typo(t.apellido1, r) + "/" + t.nombre).ToUpper();   // una sola letra cambiada
                break;
            case Flaw.WrongDate:
                t.bpFecha = today.AddDays(subtle ? (r.NextDouble() < 0.5 ? -1 : 1) : (r.NextDouble() < 0.5 ? -r.Next(1, 6) : r.Next(1, 6)));
                break;
            case Flaw.FlightNotListed:
                (string code, string dest) fake;
                do { fake = Vuelos[r.Next(Vuelos.Length)]; } while (flights.Contains(fake));
                t.vuelo = fake.code;
                t.destino = fake.dest;
                break;
            case Flaw.PhotoMismatch:
                var p = look;
                p.hair = Pelos[(Array.IndexOf(Pelos, look.hair) + 1 + r.Next(Pelos.Length - 1)) % Pelos.Length];
                p.glasses = !look.glasses;
                if (!female) p.beard = !look.beard;
                p.bald = false;
                t.foto = p;
                t.frase = Loc.T(FrasesImpostor[r.Next(FrasesImpostor.Length)]);
                break;
            case Flaw.BadDocNumber:
                t.docNum = r.NextDouble() < 0.5 ? n.ToString().Substring(1) + Letras[n % 23] : n.ToString() + r.Next(10);
                break;
        }
        Answers(t, r);
        return t;
    }

    // Cambia una letra para que se parezca mucho (Garcia -> Garsia)
    static string Typo(string s, System.Random r)
    {
        string[,] swaps = { { "c", "s" }, { "z", "s" }, { "v", "b" }, { "b", "v" }, { "i", "y" }, { "ll", "y" }, { "rr", "r" }, { "n", "m" }, { "o", "a" }, { "e", "a" } };
        string low = s.ToLower();
        for (int tries = 0; tries < 20; tries++)
        {
            int k = r.Next(swaps.GetLength(0));
            int i = low.IndexOf(swaps[k, 0], 1);
            if (i > 0) return s.Substring(0, i) + swaps[k, 1] + s.Substring(i + swaps[k, 0].Length);
        }
        return s.Length > 2 ? s.Substring(0, s.Length - 1) + "s" : s + "s";
    }

    static readonly string[] Motivos = { "Vacaciones.", "Trabajo, una reunión.", "Voy a ver a mi familia.", "Un congreso.", "Turismo, unos días.", "Una boda." };
    static readonly string[] Dudas = { "Eh... ", "Pues... ", "A ver... ", "Mmm... " };

    // Lo que contesta. Los impostores y los fugitivos a veces se equivocan.
    static void Answers(Traveler t, System.Random r)
    {
        bool liar = t.flaw == Flaw.PhotoMismatch || t.flaw == Flaw.Wanted;
        var born = t.nacimiento;
        if (liar && r.NextDouble() < 0.75) born = born.AddYears(r.Next(2, 9) * (r.NextDouble() < 0.5 ? -1 : 1)).AddDays(r.Next(1, 200));
        t.respNacimiento = (liar ? Loc.T(Dudas[r.Next(Dudas.Length)]) : "") + Loc.F("El {0}.", born.ToString("dd/MM/yyyy"));

        string dest = t.destino;
        if (liar && r.NextDouble() < 0.35)
        {
            string other;
            do { other = Vuelos[r.Next(Vuelos.Length)].dest; } while (other == dest);
            dest = other;
        }
        t.respDestino = (liar ? Loc.T(Dudas[r.Next(Dudas.Length)]) : "") + Loc.F("A {0}.", Capital(Loc.T(dest)));
        t.respMotivo = Loc.T(t.flaw == Flaw.Contraband ? "Negocios. No hace falta que mire la maleta." : Motivos[r.Next(Motivos.Length)]);
    }

    // "NUEVA YORK" -> "Nueva York"
    static string Capital(string s) => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant());
}