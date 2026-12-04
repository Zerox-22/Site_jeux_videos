namespace SiteJeuxVideos.Models;

/// <summary>Une vidéo YouTube intégrée (identifiant + playlist facultative).</summary>
public record Video(string Id, string Titre, string? Playlist = null)
{
    /// <summary>Adresse d'intégration « sans cookies » de YouTube.</summary>
    public string Embed => Playlist is null
        ? $"https://www.youtube-nocookie.com/embed/{Id}"
        : $"https://www.youtube-nocookie.com/embed/{Id}?list={Playlist}";
}

/// <summary>Un jeu PC avec ses clips.</summary>
/// <param name="Slug">Segment d'adresse de la page (ex. « doom-the-dark-ages »).</param>
/// <param name="AncienFichier">Nom de l'ancienne page HTML, pour rediriger les anciens liens.</param>
public record Jeu(string Slug, string Nom, string AncienFichier, Video[] Videos, bool Live = false);

/// <summary>Un projet (C# ou Unity) avec ses liens et vidéos.</summary>
public record Projet(string Nom, string Description, string Lien, string TexteLien,
    string? LienSecondaire = null, string? TexteLienSecondaire = null, Video[]? Videos = null);

/// <summary>Un logiciel conseillé.</summary>
public record Logiciel(string Nom, string Description, string Lien);

/// <summary>Toutes les données du site, au même endroit.</summary>
public static class SiteData
{
    public const string Auteur = "Zerox-22";
    public const string Github = "https://github.com/Zerox-22";

    public static readonly Jeu[] Jeux =
    [
        new("infestation-the-new-z", "Infestation : The New Z", "infestation_the_new_z.html",
            [new("2YUL2vd6Uz4", "Infestation : The New Z — clip 1"), new("Y2vh4vtyhKc", "Infestation : The New Z — clip 2")]),
        new("red-dead-redemption-2", "Red Dead Redemption II", "red_dead_redemption_II.html",
            [new("uPPKJHxY6sI", "Red Dead Redemption II — clip 1"), new("meRB7yIvl1s", "Red Dead Redemption II — clip 2")]),
        new("war-thunder", "War Thunder", "war_thunder.html",
            [new("y6_HXdA9wJo", "War Thunder")]),
        new("cs-go", "CS GO", "CS_GO.html",
            [new("k1_fz-4rVEE", "CS GO")]),
        new("aliens-dark-descent", "Aliens : Dark Descent", "aliens_dark_descent.html",
            [new("HambbjndL7I", "Aliens : Dark Descent")]),
        new("doom-3-bfg-edition", "DOOM 3 BFG Edition", "doom_3_bfg_edition.html",
            [new("UuUQ6azs8EU", "DOOM 3 BFG Edition")]),
        new("doom-the-dark-ages", "DOOM : The Dark Ages", "doom_the_dark_ages.html",
            [new("PKfPnqzMrws", "DOOM : The Dark Ages — clip 1"), new("KT6mwwCpN4Q", "DOOM : The Dark Ages — clip 2")]),
        new("gears-of-war-reloaded", "Gears of War : Reloaded", "gears_of_war_reloaded.html",
            [new("CHq94SHt_sU", "Gears of War : Reloaded", "PLjcfJ1fDWWbhyIrXaYwEb3g6LES9uvW6f")]),
        new("overwatch-2", "Overwatch 2", "overwatch_II.html",
            [new("o_Ob85hNdt0", "Overwatch 2 — 2025"), new("ZHPA7IcXlwg", "Overwatch 2 — clip 2"), new("IrkvibOOGu0", "Overwatch 2 — clip 3")]),
        new("sniper-elite-resistance", "Sniper Elite : Resistance", "sniper_elite_resistance.html",
            [new("QZD5yfLwnZ8", "Sniper Elite : Resistance", "PLjcfJ1fDWWbjya-i7pbAsBpI3_AG2C30a")]),
        new("wolfenstein-the-new-order", "Wolfenstein : The New Order", "wolfenstein_the_new_order.html",
            [new("aWlEZO9Uxko", "Wolfenstein : The New Order", "PLjcfJ1fDWWbjkvemz-CWGwN9kRtn5GtR8")]),
        new("avowed", "Avowed", "awowed.html",
            [new("eptP1AudL_w", "Avowed")]),
        new("forza-horizon-5", "Forza Horizon 5", "forza_horizon_5.html",
            [new("o5meQoysJhQ", "Live Forza Horizon 5", "PLjcfJ1fDWWbjjNhotzES7yE4uc6VNs8-_")], Live: true),
        new("mass-effect", "Mass Effect", "mass_effect.html",
            [new("8oa_I6OAuFI", "Live Mass Effect")], Live: true),
        new("doom-the-dark-ages-live", "DOOM : The Dark Ages (live)", "doom_the_dark_ages_II.html",
            [new("iir4P3gchvw", "Live DOOM : The Dark Ages")], Live: true),
        new("resident-evil-4", "Resident Evil 4", "resident_evil_4.html",
            [new("zP9qo4KOgiA", "Resident Evil 4 — clip 1"), new("XxSAKmDLPUE", "Resident Evil 4 — clip 2")])
    ];

    public static readonly Projet[] ProjetsCSharp =
    [
        new("ProCopyPaste", "Application Windows de copier-coller.",
            "https://drive.google.com/file/d/118Q6WXXW3-FkCkPq_pEONxQJqvF2NYUQ/view?usp=sharing", "Télécharger (Google Drive)",
            "https://github.com/Zerox-22/ProCopyPaste", "Code source (GitHub)"),
        new("ProWord", "Traitement de texte développé en C#.",
            "https://drive.google.com/file/d/1gMf3mLASwJD58W8Ph-Ub8_orN1eXz1ua/view?usp=sharing", "Télécharger (Google Drive)",
            "https://github.com/Zerox-22/ProWord", "Code source (GitHub)"),
        new("ProWebBrowser", "Navigateur web développé en C#.",
            "https://drive.google.com/file/d/1nP0PG8wM5KL7GRpmkRA42i1Lnod-QXZj/view?usp=sharing", "Télécharger (Google Drive)",
            "https://github.com/Zerox-22/ProWebBrowser", "Code source (GitHub)")
    ];

    public static readonly Projet[] ProjetsUnity =
    [
        new("Flappy Copter", "Un petit hélico, de grands ratés ! Jeu d'arcade Android créé avec Unity.",
            "https://play.google.com/store/search?q=flappy+copter&c=apps", "Voir sur Google Play",
            Videos: [new("PGOnO-2tJQw", "Découvre Flappy Copter")]),
        new("Amzer", "Application Météo & Prévisions pour téléphone et tablette.",
            "https://play.google.com/store/apps/details?id=com.jpc.v2&hl=fr", "Voir sur Google Play",
            Videos: [new("zRavjIHTvYs", "AMZER - Météo & Prévisions"), new("FG0_0dlqpPU", "Amzer - Météo & Prévisions pour tablette")])
    ];

    public static readonly Logiciel[] Logiciels =
    [
        new("GitHub", "Compte nécessaire pour récupérer le code de mes projets.", "https://github.com/"),
        new("Visual Studio Community", "Environnement gratuit pour ouvrir et compiler mes projets C#.", "https://visualstudio.microsoft.com/fr/downloads")
    ];

    /// <summary>Anciennes pages HTML → nouvelles adresses (relatives à la base du site).</summary>
    public static readonly Dictionary<string, string> AnciennesPages = BuildAnciennesPages();

    private static Dictionary<string, string> BuildAnciennesPages()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["index.html"] = "",
            ["liste_jeux.html"] = "clips",
            ["mes_projets_c.html"] = "projets-csharp",
            ["page2.html"] = "projets-csharp",
            ["projets_C.html"] = "projets-csharp",
            ["mes_projets_unity_2D.html"] = "projets-unity",
            ["page1.html"] = "projets-unity",
            ["logiciels.html"] = "logiciels"
        };
        foreach (var j in Jeux)
        {
            d[j.AncienFichier] = $"clips/{j.Slug}";
        }
        return d;
    }
}
