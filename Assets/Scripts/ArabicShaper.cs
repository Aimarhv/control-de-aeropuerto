using System.Collections.Generic;
using System.Text;

// Prepara texto árabe para los carteles 3D (TextMesh), que no saben escribir árabe:
//  1) cambia cada letra por su forma unida (aislada, final, inicial o media) y junta lam + alif,
//  2) le da la vuelta a cada trozo en árabe (se lee de derecha a izquierda).
// Los números y las letras latinas se quedan como están. En los textos de la tabla,
// cada trozo árabe va en orden de lectura y los trozos se colocan de izquierda a derecha.
public static class ArabicShaper
{
    // letra -> { aislada, final, inicial, media } (0 = esa forma no existe: solo se une por la derecha)
    static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
    {
        { 'ء', new[] { 'ء', 'ء', '\0', '\0' } },           // ء
        { 'آ', new[] { 'ﺁ', 'ﺂ', '\0', '\0' } },           // آ
        { 'أ', new[] { 'ﺃ', 'ﺄ', '\0', '\0' } },           // أ
        { 'ؤ', new[] { 'ﺅ', 'ﺆ', '\0', '\0' } },           // ؤ
        { 'إ', new[] { 'ﺇ', 'ﺈ', '\0', '\0' } },           // إ
        { 'ئ', new[] { 'ﺉ', 'ﺊ', 'ﺋ', 'ﺌ' } },   // ئ
        { 'ا', new[] { 'ﺍ', 'ﺎ', '\0', '\0' } },           // ا
        { 'ب', new[] { 'ﺏ', 'ﺐ', 'ﺑ', 'ﺒ' } },   // ب
        { 'ة', new[] { 'ﺓ', 'ﺔ', '\0', '\0' } },           // ة
        { 'ت', new[] { 'ﺕ', 'ﺖ', 'ﺗ', 'ﺘ' } },   // ت
        { 'ث', new[] { 'ﺙ', 'ﺚ', 'ﺛ', 'ﺜ' } },   // ث
        { 'ج', new[] { 'ﺝ', 'ﺞ', 'ﺟ', 'ﺠ' } },   // ج
        { 'ح', new[] { 'ﺡ', 'ﺢ', 'ﺣ', 'ﺤ' } },   // ح
        { 'خ', new[] { 'ﺥ', 'ﺦ', 'ﺧ', 'ﺨ' } },   // خ
        { 'د', new[] { 'ﺩ', 'ﺪ', '\0', '\0' } },           // د
        { 'ذ', new[] { 'ﺫ', 'ﺬ', '\0', '\0' } },           // ذ
        { 'ر', new[] { 'ﺭ', 'ﺮ', '\0', '\0' } },           // ر
        { 'ز', new[] { 'ﺯ', 'ﺰ', '\0', '\0' } },           // ز
        { 'س', new[] { 'ﺱ', 'ﺲ', 'ﺳ', 'ﺴ' } },   // س
        { 'ش', new[] { 'ﺵ', 'ﺶ', 'ﺷ', 'ﺸ' } },   // ش
        { 'ص', new[] { 'ﺹ', 'ﺺ', 'ﺻ', 'ﺼ' } },   // ص
        { 'ض', new[] { 'ﺽ', 'ﺾ', 'ﺿ', 'ﻀ' } },   // ض
        { 'ط', new[] { 'ﻁ', 'ﻂ', 'ﻃ', 'ﻄ' } },   // ط
        { 'ظ', new[] { 'ﻅ', 'ﻆ', 'ﻇ', 'ﻈ' } },   // ظ
        { 'ع', new[] { 'ﻉ', 'ﻊ', 'ﻋ', 'ﻌ' } },   // ع
        { 'غ', new[] { 'ﻍ', 'ﻎ', 'ﻏ', 'ﻐ' } },   // غ
        { 'ف', new[] { 'ﻑ', 'ﻒ', 'ﻓ', 'ﻔ' } },   // ف
        { 'ق', new[] { 'ﻕ', 'ﻖ', 'ﻗ', 'ﻘ' } },   // ق
        { 'ك', new[] { 'ﻙ', 'ﻚ', 'ﻛ', 'ﻜ' } },   // ك
        { 'ل', new[] { 'ﻝ', 'ﻞ', 'ﻟ', 'ﻠ' } },   // ل
        { 'م', new[] { 'ﻡ', 'ﻢ', 'ﻣ', 'ﻤ' } },   // م
        { 'ن', new[] { 'ﻥ', 'ﻦ', 'ﻧ', 'ﻨ' } },   // ن
        { 'ه', new[] { 'ﻩ', 'ﻪ', 'ﻫ', 'ﻬ' } },   // ه
        { 'و', new[] { 'ﻭ', 'ﻮ', '\0', '\0' } },           // و
        { 'ى', new[] { 'ﻯ', 'ﻰ', '\0', '\0' } },           // ى
        { 'ي', new[] { 'ﻱ', 'ﻲ', 'ﻳ', 'ﻴ' } },   // ي
    };

    static bool IsArabic(char c) => c >= '؀' && c <= 'ۿ' || c >= 'ﹰ' && c <= '﻿';
    static bool JoinsLeft(char c) => Forms.TryGetValue(c, out var f) && f[2] != '\0';    // se une con la siguiente
    static bool Joins(char c) => Forms.ContainsKey(c) && c != 'ء';

    public static string Shape(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        var lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++) lines[i] = ShapeLine(lines[i]);
        return string.Join("\n", lines);
    }

    static string ShapeLine(string s)
    {
        // Quitar tildes arabes (harakat): el TextMesh no las coloca bien
        var clean = new StringBuilder();
        foreach (var c in s) if (c < 'ً' || c > 'ٟ') clean.Append(c);
        s = clean.ToString();

        // 1) Formas unidas
        var shaped = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (!Forms.TryGetValue(c, out var f)) { shaped.Append(c); continue; }
            bool prev = i > 0 && JoinsLeft(s[i - 1]);
            char next = i + 1 < s.Length ? s[i + 1] : '\0';
            // lam + alif = una sola letra
            if (c == 'ل' && (next == 'ا' || next == 'أ' || next == 'إ' || next == 'آ'))
            {
                char lig = next == 'آ' ? 'ﻵ' : next == 'أ' ? 'ﻷ' : next == 'إ' ? 'ﻹ' : 'ﻻ';
                shaped.Append(prev ? (char)(lig + 1) : lig);
                i++;
                continue;
            }
            bool nxt = Joins(next) && f[2] != '\0';
            int form = prev && nxt ? 3 : prev ? 1 : nxt ? 2 : 0;
            char g = f[form] != '\0' ? f[form] : f[prev ? 1 : 0];
            shaped.Append(g);
        }

        // 2) Dar la vuelta a cada trozo en arabe (letras y los espacios entre ellas)
        string t = shaped.ToString();
        var result = new StringBuilder();
        int k = 0;
        while (k < t.Length)
        {
            if (!IsArabic(t[k])) { result.Append(t[k]); k++; continue; }
            int end = k;
            while (end + 1 < t.Length && (IsArabic(t[end + 1]) || (t[end + 1] == ' ' && NextArabic(t, end + 1)))) end++;
            for (int j = end; j >= k; j--) result.Append(t[j]);
            k = end + 1;
        }
        return result.ToString();
    }

    // Despues de estos espacios sigue habiendo arabe (para no cortar las frases de varias palabras)
    static bool NextArabic(string t, int i)
    {
        while (i < t.Length && t[i] == ' ') i++;
        return i < t.Length && IsArabic(t[i]);
    }
}
