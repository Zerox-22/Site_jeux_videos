using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SiteJeuxVideos.Models;

namespace SiteJeuxVideos.Services;

/// <summary>Résultat d'une inscription ou d'une connexion.</summary>
public sealed record ResultatAuth(bool Reussi, string Message);

/// <summary>
/// Inscription, connexion et session des membres, via l'API d'authentification de Supabase.
/// Les mots de passe ne sont jamais stockés dans le navigateur : seuls les jetons de session le sont.
/// </summary>
public sealed class Authentification(HttpClient http, IJSRuntime js, NavigationManager navigation)
{
    private const string CleStockage = "zerox22-session";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private Session? session;
    private Task? chargement;

    /// <summary>Prévient l'interface quand on se connecte ou se déconnecte.</summary>
    public event Action? Modifie;

    public bool EstConnecte => session is not null;
    public string Identifiant => session?.Identifiant ?? "";
    public string Email => session?.Email ?? "";

    /// <summary>Recharge la session enregistrée (une seule fois) et la renouvelle si besoin.</summary>
    public Task ChargerAsync() => chargement ??= RestaurerAsync();

    public async Task<ResultatAuth> InscrireAsync(string identifiant, string email, string motDePasse, string jetonCaptcha)
    {
        var corps = new
        {
            email = email.Trim(),
            password = motDePasse,
            data = new { identifiant = identifiant.Trim() },
            gotrue_meta_security = new { captcha_token = jetonCaptcha }
        };

        // Utiliser la base du site, qui inclut le dossier du dépôt sur GitHub Pages.
        var retour = Uri.EscapeDataString(navigation.BaseUri);
        var (ok, contenu) = await EnvoyerAsync($"/auth/v1/signup?redirect_to={retour}", corps);
        if (!ok)
        {
            return new(false, TraduireErreur(contenu));
        }

        // Si la confirmation par e-mail est activée, Supabase ne renvoie pas encore de session.
        var reponse = Lire<ReponseSession>(contenu);
        if (reponse?.AccessToken is { Length: > 0 })
        {
            await OuvrirSessionAsync(reponse);
            return new(true, "Inscription réussie, vous êtes connecté.");
        }
        return new(true, "Inscription enregistrée. Ouvrez l'e-mail de confirmation (pensez à regarder dans vos courriers indésirables), puis connectez-vous.");
    }

    public async Task<ResultatAuth> ConnecterAsync(string connexion, string motDePasse, string jetonCaptcha)
    {
        var saisie = connexion.Trim();
        var (ok, contenu) = saisie.Contains('@')
            ? await EnvoyerAsync("/auth/v1/token?grant_type=password", new
            {
                email = saisie,
                password = motDePasse,
                gotrue_meta_security = new { captcha_token = jetonCaptcha }
            })
            : await EnvoyerAsync("/functions/v1/connexion-identifiant", new
            {
                identifiant = saisie,
                password = motDePasse,
                captcha_token = jetonCaptcha
            });
        if (!ok)
        {
            return new(false, TraduireErreur(contenu));
        }

        var reponse = Lire<ReponseSession>(contenu);
        if (reponse?.AccessToken is not { Length: > 0 })
        {
            return new(false, "Réponse inattendue du serveur. Réessayez.");
        }
        await OuvrirSessionAsync(reponse);
        return new(true, $"Bienvenue {Identifiant} !");
    }

    public async Task DeconnecterAsync()
    {
        if (session is not null)
        {
            try
            {
                using var requete = Requete(HttpMethod.Post, "/auth/v1/logout");
                requete.Headers.Authorization = new("Bearer", session.AccessToken);
                await http.SendAsync(requete);   // révoque le jeton côté serveur
            }
            catch
            {
                // Hors ligne : la session locale est quand même supprimée.
            }
        }
        await FermerSessionAsync();
    }

    // ----- Session -----

    private async Task RestaurerAsync()
    {
        try
        {
            var texte = await js.InvokeAsync<string?>("localStorage.getItem", CleStockage);
            session = string.IsNullOrEmpty(texte) ? null : JsonSerializer.Deserialize<Session>(texte, Json);
        }
        catch
        {
            session = null;
        }

        if (session is not null && session.ExpireLe <= DateTimeOffset.UtcNow.AddMinutes(1))
        {
            await RenouvelerAsync();
        }
        Modifie?.Invoke();
    }

    private async Task RenouvelerAsync()
    {
        var (ok, contenu) = await EnvoyerAsync("/auth/v1/token?grant_type=refresh_token",
            new { refresh_token = session!.RefreshToken });
        var reponse = ok ? Lire<ReponseSession>(contenu) : null;
        if (reponse?.AccessToken is { Length: > 0 })
        {
            await OuvrirSessionAsync(reponse);
        }
        else
        {
            await FermerSessionAsync();
        }
    }

    private async Task OuvrirSessionAsync(ReponseSession r)
    {
        session = new Session
        {
            AccessToken = r.AccessToken!,
            RefreshToken = r.RefreshToken ?? "",
            ExpireLe = DateTimeOffset.UtcNow.AddSeconds(r.ExpiresIn > 0 ? r.ExpiresIn : 3600),
            Email = r.User?.Email ?? "",
            Identifiant = r.User?.Metadonnees?.Identifiant ?? ""
        };
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", CleStockage, JsonSerializer.Serialize(session, Json));
        }
        catch
        {
            // Stockage indisponible : la session vaudra pour cet onglet seulement.
        }
        Modifie?.Invoke();
    }

    private async Task FermerSessionAsync()
    {
        session = null;
        try
        {
            await js.InvokeVoidAsync("localStorage.removeItem", CleStockage);
        }
        catch
        {
            // Ignoré
        }
        Modifie?.Invoke();
    }

    // ----- Appels HTTP -----

    private static HttpRequestMessage Requete(HttpMethod methode, string chemin)
    {
        var requete = new HttpRequestMessage(methode, ConfigurationSite.SupabaseUrl + chemin);
        requete.Headers.Add("apikey", ConfigurationSite.SupabaseClePublique);
        return requete;
    }

    private async Task<(bool Ok, string Contenu)> EnvoyerAsync(string chemin, object corps)
    {
        try
        {
            using var requete = Requete(HttpMethod.Post, chemin);
            requete.Content = JsonContent.Create(corps);
            using var reponse = await http.SendAsync(requete);
            return (reponse.IsSuccessStatusCode, await reponse.Content.ReadAsStringAsync());
        }
        catch
        {
            return (false, "");
        }
    }

    private static T? Lire<T>(string contenu)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(contenu, Json);
        }
        catch
        {
            return default;
        }
    }

    /// <summary>Messages compréhensibles, sans révéler si un compte existe.</summary>
    private static string TraduireErreur(string contenu)
    {
        var code = Lire<ErreurSupabase>(contenu)?.ErrorCode ?? "";
        return code switch
        {
            "invalid_credentials" => "Identifiant, e-mail ou mot de passe incorrect.",
            "login_unavailable" => "Connexion par identifiant indisponible. Réessayez ou utilisez votre adresse e-mail.",
            "email_not_confirmed" => "Confirmez d'abord votre adresse avec le lien reçu par e-mail (regardez aussi dans vos courriers indésirables).",
            "captcha_failed" => "La vérification anti-robot a échoué. Recommencez-la.",
            "weak_password" => "Mot de passe trop faible : au moins 10 caractères avec lettres et chiffres.",
            "over_request_rate_limit" or "over_email_send_rate_limit" => "Trop de tentatives. Patientez quelques minutes.",
            "validation_failed" or "email_address_invalid" => "Adresse e-mail invalide.",
            "signup_disabled" => "Les inscriptions sont fermées pour le moment.",
            "unexpected_failure" => "Inscription impossible pour le moment : identifiant déjà pris ou e-mail de confirmation non envoyé.",
            _ when contenu.Length == 0 => "Serveur injoignable. Vérifiez votre connexion.",
            _ => "Une erreur est survenue. Réessayez."
        };
    }

    // ----- Formats JSON -----

    private sealed class Session
    {
        public string AccessToken { get; set; } = "";
        public string RefreshToken { get; set; } = "";
        public DateTimeOffset ExpireLe { get; set; }
        public string Email { get; set; } = "";
        public string Identifiant { get; set; } = "";
    }

    private sealed class ReponseSession
    {
        [JsonPropertyName("access_token")] public string? AccessToken { get; set; }
        [JsonPropertyName("refresh_token")] public string? RefreshToken { get; set; }
        [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; }
        [JsonPropertyName("user")] public Utilisateur? User { get; set; }
    }

    private sealed class Utilisateur
    {
        [JsonPropertyName("email")] public string? Email { get; set; }
        [JsonPropertyName("user_metadata")] public Metadonnees? Metadonnees { get; set; }
    }

    private sealed class Metadonnees
    {
        [JsonPropertyName("identifiant")] public string? Identifiant { get; set; }
    }

    private sealed class ErreurSupabase
    {
        [JsonPropertyName("error_code")] public string? ErrorCode { get; set; }
    }
}
