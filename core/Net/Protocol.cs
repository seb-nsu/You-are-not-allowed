using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;

namespace KommstHierNichtRein.Core.Net;

/// <summary>Nachrichten zwischen Host und Clients, als JSON über <see cref="INetTransport"/>.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "t")]
[JsonDerivedType(typeof(HelloMessage), "hello")]
[JsonDerivedType(typeof(LobbyMessage), "lobby")]
[JsonDerivedType(typeof(CommandMessage), "cmd")]
[JsonDerivedType(typeof(StateMessage), "state")]
[JsonDerivedType(typeof(ErrorMessage), "error")]
[JsonDerivedType(typeof(MirrorMessage), "mirror")]
[JsonDerivedType(typeof(KickedMessage), "kicked")]
[JsonDerivedType(typeof(PacksMessage), "packs")]
public abstract record NetMessage;

/// <summary>Client meldet sich beim Host an.</summary>
/// <param name="Stamp">Eigener Türsteher-Stempel aus dem Karrierelevel (5.6); fehlt bei älteren Clients.</param>
public sealed record HelloMessage(string Name, int Protocol, string? Stamp = null) : NetMessage;

/// <summary>Wer in der Lobby ist (Host zuerst).</summary>
public sealed record LobbyMessage(IReadOnlyList<LobbyPlayer> Players) : NetMessage;

public sealed record LobbyPlayer(string Id, string Name, string? Stamp = null);

/// <param name="Plea">Wer beim Abschicken vorsprach; nur bei Befehlen, die ohne Ziel für den aktuellen Gast gelten
/// (<see cref="PleaRef.Needed"/>). Fehlt bei älteren Clients, dann prüft der Host nicht.</param>
public sealed record CommandMessage(GameCommand Command, PleaRef? Plea = null) : NetMessage;

/// <summary>
/// Auf welches Plädoyer sich ein Befehl bezieht. Kommt er verspätet an, ist vielleicht schon der nächste Gast dran: Ohne
/// diese Angabe würde ein zweites „Plädoyer beenden“ den Nächsten überspringen und ein Tipp beim Falschen landen.
/// </summary>
/// <param name="GuestId">Gast, der gerade vorspricht; null außerhalb der Plädoyers.</param>
public sealed record PleaRef(int Night, int Round, string? GuestId)
{
    public static bool Needed(GameCommand command) => command is EndPlea or PlaceBet or ConfirmCodeword;

    public static PleaRef Of(MatchState state) => new(state.Night, state.RoundIndex,
        state.Round.Phase == RoundPhase.Plea ? state.Round.Queue[state.Round.Current] : null);
}

/// <summary>Für den Empfänger geschwärzter Zustand.</summary>
public sealed record StateMessage(MatchState State) : NetMessage;

public sealed record ErrorMessage(string Reason) : NetMessage;

/// <summary>Ungeschwärzter Zustand für den nächsten in der Nachfolge-Liste, damit er bei Host-Ausfall übernehmen kann (3.6).</summary>
public sealed record MirrorMessage(MatchState State) : NetMessage;

/// <summary>Eigene Kartenpakete des Hosts (Workshop 5.3) als JSON, kommen vor dem ersten Zustand an.</summary>
public sealed record PacksMessage(IReadOnlyList<string> Packs) : NetMessage;

/// <summary>Der Host hat den Empfänger rausgeworfen (3.8).</summary>
public sealed record KickedMessage : NetMessage;

public static class Protocol
{
    /// <summary>Erhöhen, sobald sich Nachrichten oder Zustand inkompatibel ändern.</summary>
    public const int Version = 7;

    public static byte[] Encode(NetMessage message) => JsonSerializer.SerializeToUtf8Bytes(message, StateJson.Options);

    /// <summary>Liest eine Nachricht; kaputte oder fremde Pakete ergeben <c>null</c>.</summary>
    public static NetMessage? Decode(byte[] data)
    {
        try
        {
            return JsonSerializer.Deserialize<NetMessage>(data, StateJson.Options);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (System.NotSupportedException)
        {
            return null;
        }
    }
}
