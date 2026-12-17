using System.Collections.Generic;

// Historia entre dias: mensajes de casa y del "senor X" segun lo que haya pasado.
public static class Story
{
    // Estado de la familia que va cambiando con lo que pagas
    public class Family
    {
        public int hungryDays;     // dias seguidos sin pagar la comida
        public int coldDays;       // dias seguidos sin calefaccion
        public bool grandpaSick;   // el abuelo enferma el dia 3
        public int sickUnpaid;     // dias seguidos sin pagar sus medicinas
        public bool grandpaCured;

        public string Status()
        {
            var parts = new List<string>();
            if (hungryDays > 0) parts.Add(Loc.T("con hambre"));
            if (coldDays > 0) parts.Add(Loc.T("con frío"));
            if (grandpaSick && !grandpaCured) parts.Add(Loc.T(sickUnpaid > 0 ? "abuelo muy enfermo" : "abuelo enfermo"));
            return parts.Count == 0 ? Loc.T("Bien") : string.Join(", ", parts);
        }

        // La familia se va si pasa demasiado
        public bool Gone => hungryDays >= 2 || sickUnpaid >= 2 || (hungryDays >= 1 && coldDays >= 2);
    }

    // Mensaje que llega al empezar cada dia: (quien, texto)
    public static (string from, string text) Morning(int day, Family f, int corruption)
    {
        if (day == 1) return ("Lucía, tu hija", "¡Mucha suerte en tu primer día en el aeropuerto! Esta noche te esperamos para cenar.");

        if (f.hungryDays > 0) return ("Lucía, tu hija", "Anoche no había nada para cenar... ¿Hoy podremos comprar comida?");
        if (f.coldDays > 0 && day != 3) return ("Lucía, tu hija", "En casa hace muchísimo frío. El abuelo no para de toser.");

        switch (day)
        {
            case 2: return ("Un sobre sin remite", "Algunos viajeros te ofrecerán dinero. Un control de seguridad es un sitio muy solitario... nadie tiene por qué enterarse.\n— X");
            case 3: return ("Lucía, tu hija", "El abuelo se ha puesto enfermo. El médico dice que necesita medicinas: 20 € al día.");
            case 4:
                if (f.grandpaSick && f.sickUnpaid > 0) return ("Lucía, tu hija", "El abuelo está peor. Por favor, compra sus medicinas hoy.");
                if (corruption > 0) return ("Un sobre sin remite", "Has sido listo. Sigue así y todos saldremos ganando.\n— X");
                return ("Lucía, tu hija", "El abuelo ya está mejor gracias a las medicinas. ¡Te queremos!");
            case 5:
                if (corruption > 0) return ("Asuntos Internos", "Recordatorio: este mes se revisarán las cuentas de todo el personal de seguridad.");
                return ("Lucía, tu hija", "¡Último día del mes! Mañana cobras. Estamos orgullosos de ti.");
        }
        // Modo infinito: mensajes variados
        string[] extra =
        {
            "¿Otra vez de turno? Te echamos de menos en casa.",
            "Lucía ha sacado un 9 en el examen de mates. ¡Quería contártelo!",
            "El abuelo dice que eres el mejor guardia de todo el aeropuerto.",
            "Hoy hemos cenado lentejas. Te hemos guardado un plato.",
            "Dicen en las noticias que buscan a un fugitivo en el aeropuerto. Ten cuidado.",
        };
        return ("Lucía, tu hija", extra[day % extra.Length]);
    }
}
