using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using KommstHierNichtRein.Core.Workshop;
using Steamworks;

namespace KommstHierNichtRein.Net;

/// <summary>
/// Steam Workshop (<c>SteamUGC</c>, Umsetzungsplan 5.3): eigene Kartenpakete hochladen und abonnierte lesen. Jedes
/// Workshop-Objekt ist ein Ordner mit <see cref="PackFile"/>. Unter der Test-App 480 („Spacewar“) bleibt alles aus,
/// damit nichts in einem fremden Workshop landet; es braucht die eigene App-ID aus dem Partnerkonto.
/// </summary>
public static class SteamWorkshop
{
    public const string PackFile = "pack.json";

    /// <summary>Workshop nutzbar: Steam läuft und die App-ID ist nicht die Test-App.</summary>
    public static bool Available => SteamService.Available && SteamService.AppId != SteamService.TestAppId;

    /// <summary>Warum der Workshop aus ist (für den Tooltip im Editor), sonst leer.</summary>
    public static string Reason =>
        !SteamService.Available ? "STEAM_UNAVAILABLE" : SteamService.AppId == SteamService.TestAppId ? "WORKSHOP_NEEDS_APPID" : "";

    /// <summary>Pakete aller abonnierten und installierten Workshop-Objekte als JSON.</summary>
    public static IReadOnlyList<string> SubscribedJsons()
    {
        var list = new List<string>();
        if (!Available) return list;
        uint count = SteamUGC.GetNumSubscribedItems();
        if (count == 0) return list;
        var items = new PublishedFileId_t[count];
        count = SteamUGC.GetSubscribedItems(items, count);
        for (int i = 0; i < count; i++)
        {
            if (!SteamUGC.GetItemInstallInfo(items[i], out _, out string folder, 1024, out _)) continue;
            string path = Path.Combine(folder, PackFile);
            if (File.Exists(path)) list.Add(File.ReadAllText(path));
        }
        return list;
    }

    private static CallResult<CreateItemResult_t>? _created;
    private static CallResult<SubmitItemUpdateResult_t>? _submitted;

    /// <summary>
    /// Paket hochladen: legt beim ersten Mal ein Workshop-Objekt an, schreibt <see cref="PackFile"/> in einen eigenen
    /// Ordner unter <c>user://workshop/</c> und reicht ihn ein. <paramref name="done"/> bekommt Erfolg und Meldung.
    /// </summary>
    public static void Upload(PackDraft pack, Action<bool, string> done)
    {
        if (!Available) { done(false, Reason); return; }
        string folder = ProjectSettings.GlobalizePath($"user://workshop/{pack.Id}");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, PackFile), pack.ToJson(indented: false));
        _created = CallResult<CreateItemResult_t>.Create((r, io) =>
        {
            if (io || r.m_eResult != EResult.k_EResultOK) { done(false, $"CreateItem: {r.m_eResult}"); return; }
            var handle = SteamUGC.StartItemUpdate(SteamUtils.GetAppID(), r.m_nPublishedFileId);
            SteamUGC.SetItemTitle(handle, pack.Title);
            SteamUGC.SetItemDescription(handle, $"{pack.CardCount} Karten · {pack.Author}");
            SteamUGC.SetItemContent(handle, folder);
            SteamUGC.SetItemVisibility(handle, ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityPublic);
            SteamUGC.SetItemTags(handle, new List<string> { "deck" });
            _submitted = CallResult<SubmitItemUpdateResult_t>.Create((u, io2) =>
                done(!io2 && u.m_eResult == EResult.k_EResultOK, u.m_bUserNeedsToAcceptWorkshopLegalAgreement ? "WORKSHOP_ACCEPT_LEGAL" : u.m_eResult.ToString()));
            _submitted.Set(SteamUGC.SubmitItemUpdate(handle, pack.Title));
        });
        _created.Set(SteamUGC.CreateItem(SteamUtils.GetAppID(), EWorkshopFileType.k_EWorkshopFileTypeCommunity));
    }
}
