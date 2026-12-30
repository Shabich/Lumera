using System.Globalization;
using System.Text;

namespace Lumera.Core.Net;

/// <summary>Une ligne de la discussion. <see cref="From"/> est le numéro du joueur dans la partie (0 : l'hôte).</summary>
public readonly record struct ChatLine(int From, string Name, string Text)
{
    /// <summary>Un message du jeu : arrivée, départ, évanouissement.</summary>
    public static ChatLine System(string text) => new(-1, "", text);
    public bool IsSystem => From < 0;
}

/// <summary>Les règles de la discussion écrite. Rien n'est jamais enregistré sur le disque.</summary>
public static class Chat
{
    public const int MaxLength = 200;

    /// <summary>
    /// Retire les caractères de contrôle et ceux, invisibles, qui inversent le sens du texte,
    /// puis coupe à <see cref="MaxLength"/>. Renvoie null s'il ne reste rien à dire.
    /// </summary>
    public static string? Clean(string text)
    {
        var clean = new StringBuilder();
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) continue;
            if (clean.Length + rune.Utf16SequenceLength > MaxLength) break;
            clean.Append(rune.ToString());
        }
        var result = clean.ToString().Trim();
        return result.Length == 0 ? null : result;
    }
}

/// <summary>Contre le bavardage en rafale : quelques messages d'un coup, puis un à la fois.</summary>
public sealed class ChatLimiter
{
    public const int Burst = 5;
    public const long RefillMs = 1500;
    private double _left = Burst;
    private long? _last;

    public bool Allow(long nowMs)
    {
        if (_last is { } last) _left = Math.Min(Burst, _left + Math.Max(0, nowMs - last) / (double)RefillMs);
        _last = nowMs;
        if (_left < 1) return false;
        _left--;
        return true;
    }
}

/// <summary>Nos derniers messages, pour les reprendre avec les flèches haut et bas.</summary>
public sealed class ChatRecall
{
    public const int Max = 30;
    private readonly List<string> _sent = [];
    private int _at;
    private string _draft = "";

    public void Add(string text)
    {
        if (_sent.Count == 0 || _sent[^1] != text) _sent.Add(text);
        if (_sent.Count > Max) _sent.RemoveAt(0);
        Rewind();
    }

    /// <summary>On repart du plus récent.</summary>
    public void Rewind() => (_at, _draft) = (_sent.Count, "");

    /// <summary>Le message d'avant ; ce qui était en train d'être écrit est mis de côté.</summary>
    public string Previous(string current)
    {
        if (_at == 0) return current;
        if (_at == _sent.Count) _draft = current;
        return _sent[--_at];
    }

    public string Next(string current)
    {
        if (_at >= _sent.Count) return current;
        return ++_at == _sent.Count ? _draft : _sent[_at];
    }
}
